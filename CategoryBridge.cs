using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ConvenientInventory.Integrations;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

namespace IntegrationInventoryChests;

/// <summary>
/// Answers Convenient Inventory's question "does this chest accept this item?" using the categories
/// stored by Convenient Chests (aEnigma). Convenient Chests has no public API for that, so the call
/// goes through reflection to <c>ModEntry.CategorizeChests.ChestAcceptsItem(Chest, Item)</c>.
/// </summary>
internal sealed class CategoryBridge : IConvenientChestAPI
{
    private readonly IMonitor monitor;
    private FieldInfo? moduleField;
    private MethodInfo? acceptsMethod;
    private bool reportedError;
    private List<Chest>? nearbyChests;
    private int nearbyChestsTick = -1;

    public CategoryBridge(IMonitor monitor)
    {
        this.monitor = monitor;
    }

    /// <summary>
    /// Called by Convenient Inventory for each nearby chest (nearest first) and each inventory item.
    /// Order of preference:
    ///   1. a chest that already holds the same item (any quality) and still has room;
    ///   2. otherwise, a chest whose Convenient Chests categories accept the item.
    /// </summary>
    public bool ChestAcceptThisItem(Chest chest, Item item)
    {
        if (chest is null || item is null)
            return false;

        // 1. Group with the same item already stored here.
        if (HoldsSameItem(chest, item) && HasRoomFor(chest, item))
            return true;

        if (!this.CategoryAccepts(chest, item))
            return false;

        // Inside a chest menu the player chose this chest, so the category alone decides.
        if (Game1.activeClickableMenu is StardewValley.Menus.ItemGrabMenu)
            return true;

        // 2. Category chest, but only if no other nearby chest already holds this item.
        return !this.GetNearbyChests().Any(other => !ReferenceEquals(other, chest) && HoldsSameItem(other, item) && HasRoomFor(other, item));
    }

    internal static bool HoldsSameItem(Chest chest, Item item)
    {
        // Only stackable items (crops, resources...). Tools, weapons and rings are never moved just because
        // the chest already has one like them.
        if (item.maximumStackSize() <= 1)
            return false;
        return chest.Items.Any(stored => stored is not null && stored.QualifiedItemId == item.QualifiedItemId);
    }

    internal static bool HasRoomFor(Chest chest, Item item)
    {
        if (chest.Items.CountItemStacks() < chest.GetActualCapacity())
            return true;
        return chest.Items.Any(stored => stored is not null && stored.canStackWith(item) && stored.Stack < stored.maximumStackSize());
    }

    /// <summary>The chests Convenient Inventory is quick stacking into, cached for the current tick.</summary>
    private List<Chest> GetNearbyChests()
    {
        if (this.nearbyChests is null || this.nearbyChestsTick != Game1.ticks)
        {
            this.nearbyChestsTick = Game1.ticks;
            try
            {
                this.nearbyChests = ConvenientInventory.QuickStack.QuickStackLogic
                    .GetTypedChestsWithinRange(Game1.player, ConvenientInventory.ModEntry.Config.QuickStack.Range)
                    .Select(typed => typed.Chest)
                    .ToList();
            }
            catch (Exception ex)
            {
                this.monitor.Log("Could not list nearby chests; grouping by existing items is skipped this time.\n" + ex, LogLevel.Trace);
                this.nearbyChests = new List<Chest>();
            }
        }
        return this.nearbyChests;
    }

    internal bool CategoryAccepts(Chest chest, Item item)
    {
        try
        {
            if (!this.Resolve())
                return false;

            // The module is created when a save loads and set to null on return to title.
            object? module = this.moduleField!.GetValue(null);
            if (module is null)
                return false;

            return (bool)this.acceptsMethod!.Invoke(module, new object[] { chest, item })!;
        }
        catch (Exception ex)
        {
            // Some item types are not supported by Convenient Chests; treat them as "not accepted".
            if (!this.reportedError)
            {
                this.reportedError = true;
                this.monitor.Log($"Convenient Chests could not check an item ({item.QualifiedItemId}); such items are skipped. Details:\n{ex.InnerException ?? ex}", LogLevel.Trace);
            }
            return false;
        }
    }

    /// <summary>Convenient Chests (aEnigma) has no item locking, so nothing is locked.</summary>
    public bool InventoryLockThisItem(Item item) => false;

    // Not used by Convenient Inventory's quick stack; present only to satisfy the interface.
    public List<string> GetSelectedChestData(Chest chest) => new();

    public Dictionary<Chest, List<string>> GetAllChestData() => new();

    public Dictionary<string, List<string>> GetAllChestDataWithStringFormat() => new();

    private bool Resolve()
    {
        if (this.moduleField is not null && this.acceptsMethod is not null)
            return true;

        Assembly? assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == "ConvenientChests");
        Type? entry = assembly?.GetType("ConvenientChests.ModEntry");
        FieldInfo? field = entry?.GetField("CategorizeChests", BindingFlags.Public | BindingFlags.Static);
        MethodInfo? method = field?.FieldType.GetMethod(
            "ChestAcceptsItem",
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            binder: null,
            types: new[] { typeof(Chest), typeof(Item) },
            modifiers: null
        );

        if (field is null || method is null)
        {
            if (!this.reportedError)
            {
                this.reportedError = true;
                this.monitor.Log("Could not find the category check inside Convenient Chests. Quick Stack will ignore categories.", LogLevel.Error);
            }
            return false;
        }

        this.moduleField = field;
        this.acceptsMethod = method;
        return true;
    }
}
