using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ConvenientInventory.QuickStack;
using ConvenientInventory.TypedChests;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace IntegrationInventoryChests;

/// <summary>
/// Stash only the item held on the cursor: pick an item up in the inventory, then click or release it on
/// Convenient Inventory's Quick Stack button. Everything else in the inventory stays put.
/// </summary>
internal sealed class HeldItemStash
{
    private readonly IModHelper helper;
    private readonly IMonitor monitor;
    private readonly CategoryBridge bridge;
    private PropertyInfo? buttonProperty;
    private bool reportedError;

    public HeldItemStash(IModHelper helper, IMonitor monitor, CategoryBridge bridge)
    {
        this.helper = helper;
        this.monitor = monitor;
        this.bridge = bridge;
    }

    public void Register()
    {
        // Pressed: click the button while holding an item. Released: drag an item from a slot and let go on the button.
        this.helper.Events.Input.ButtonPressed += (_, e) => this.OnMouse(e.Button);
        this.helper.Events.Input.ButtonReleased += (_, e) => this.OnMouse(e.Button);
    }

    private void OnMouse(SButton button)
    {
        if (button != SButton.MouseLeft || !Context.IsWorldReady)
            return;

        if (Game1.activeClickableMenu is not GameMenu gameMenu || gameMenu.pages[gameMenu.currentTab] is not InventoryPage inventoryPage)
            return;

        Item? held = Game1.player.CursorSlotItem;
        if (held is null || !ConvenientInventory.ModEntry.Config.QuickStack.IsEnabled)
            return;

        // Menus use UI coordinates. Input events run outside UI mode, where getMouseX() would divide by the
        // map zoom instead of the UI scale (they differ with Zoom Level), so ask for UI coordinates explicitly.
        int x = Game1.getMouseX(ui_scale: true);
        int y = Game1.getMouseY(ui_scale: true);
        ClickableTextureComponent? quickStackButton = this.GetQuickStackButton();
        if (quickStackButton is null)
            return;
        if (!quickStackButton.containsPoint(x, y))
        {
            this.monitor.Log($"Held {held.Name}: mouse {x},{y} is not on the Quick Stack button {quickStackButton.bounds}.");
            return;
        }

        // Keep the game and Convenient Inventory from also handling this click (that would stash the whole inventory).
        this.helper.Input.Suppress(SButton.MouseLeft);

        try
        {
            this.StashHeldItem(held, x, y);
        }
        catch (Exception ex)
        {
            this.monitor.Log("Could not stash the held item. It stays on the cursor.\n" + ex, LogLevel.Error);
        }
    }

    private void StashHeldItem(Item held, int cursorX, int cursorY)
    {
        Farmer player = Game1.player;
        List<TypedChest> nearby = QuickStackLogic.GetTypedChestsWithinRange(player, ConvenientInventory.ModEntry.Config.QuickStack.Range, sorted: true)
            .Where(typed => typed.Chest.GetType().Name != "DresserFakeChest")
            .ToList();

        // Same order as the Quick Stack button: chests that already hold this item, then chests whose category accepts it.
        IEnumerable<TypedChest> targets = nearby
            .Where(typed => CategoryBridge.HoldsSameItem(typed.Chest, held))
            .Concat(nearby.Where(typed => !CategoryBridge.HoldsSameItem(typed.Chest, held) && this.bridge.CategoryAccepts(typed.Chest, held)));

        QuickStackAnimation? animation = ConvenientInventory.ModEntry.Config.QuickStack.IsAnimationEnabled ? new QuickStackAnimation(player) : null;
        Item? remaining = held;
        bool moved = false;

        foreach (TypedChest typed in targets)
        {
            if (remaining is null)
                break;
            if (!CategoryBridge.HasRoomFor(typed.Chest, remaining))
                continue;

            int before = remaining.Stack;
            Item sprite = remaining.getOne();
            remaining = typed.Chest.addItem(remaining);

            if (remaining is null || remaining.Stack < before)
            {
                moved = true;
                animation?.AddToAnimation(typed, sprite);
            }
        }

        player.CursorSlotItem = remaining;

        if (moved)
        {
            ConvenientInventory.ConvenientInventory.AddTransferredItemSprite(new ItemGrabMenu.TransferredItemSprite(held.getOne(), cursorX - 32, cursorY - 32));
            animation?.Complete();
            this.monitor.Log($"Stashed held item {held.Name}; {(remaining is null ? "all of it" : $"{remaining.Stack} left on the cursor")}.");
        }

        if (!ConvenientInventory.ModEntry.Config.QuickStack.SuppressSoundWhenNoNearbyChests || nearby.Any())
            Game1.playSound(moved ? "Ship" : "cancel");
    }

    private ClickableTextureComponent? GetQuickStackButton()
    {
        try
        {
            this.buttonProperty ??= typeof(ConvenientInventory.ConvenientInventory).GetProperty("QuickStackButton", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)
                ?? throw new MissingMemberException("ConvenientInventory.QuickStackButton");
            return this.buttonProperty.GetValue(null) as ClickableTextureComponent;
        }
        catch (Exception ex)
        {
            if (!this.reportedError)
            {
                this.reportedError = true;
                this.monitor.Log("Could not find Convenient Inventory's Quick Stack button; stashing a held item is off.\n" + ex, LogLevel.Error);
            }
            return null;
        }
    }
}
