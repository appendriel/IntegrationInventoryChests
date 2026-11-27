using System;
using System.Linq;
using System.Reflection;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace IntegrationInventoryChests;

/// <summary>
/// Convenient Inventory already knows how to quick stack by chest categories, but it only turns that on
/// for the fork "SummerFleur.ConvenientChests". This mod plugs the original Convenient Chests (aEnigma)
/// into that same slot, so the inventory's Quick Stack button respects the categories set in each chest.
/// </summary>
public class ModEntry : Mod
{
    private const string InventoryModId = "gaussfire.ConvenientInventory";
    private const string ForkChestsModId = "SummerFleur.ConvenientChests";

    private CategoryBridge? bridge;

    public override void Entry(IModHelper helper)
    {
        // Convenient Inventory sets up its integrations in GameLaunched. This mod depends on it,
        // so it loads later and its handlers run after; SaveLoaded re-applies as a safety net.
        helper.Events.GameLoop.GameLaunched += (_, _) => this.Apply(logResult: true);
        helper.Events.GameLoop.SaveLoaded += (_, _) => this.Apply(logResult: false);

        // Stash only the item held on the cursor when it is dropped on the Quick Stack button.
        if (!helper.ModRegistry.IsLoaded(ForkChestsModId))
        {
            this.bridge = new CategoryBridge(this.Monitor);
            new HeldItemStash(helper, this.Monitor, this.bridge).Register();
        }
    }

    private void Apply(bool logResult)
    {
        if (this.Helper.ModRegistry.IsLoaded(ForkChestsModId))
        {
            if (logResult)
                this.Monitor.Log("The SummerFleur fork of Convenient Chests is installed; it already talks to Convenient Inventory, so this mod does nothing.", LogLevel.Info);
            return;
        }

        try
        {
            this.bridge ??= new CategoryBridge(this.Monitor);

            Type modIntegrations = typeof(ConvenientInventory.Integrations.IConvenientChestAPI).Assembly
                .GetType("ConvenientInventory.Integrations.ModIntegrations", throwOnError: true)!;

            FieldInfo apiField = modIntegrations.GetField("convenientChestsApi", BindingFlags.NonPublic | BindingFlags.Static)
                ?? throw new MissingFieldException("ModIntegrations.convenientChestsApi");
            MethodInfo setInstalled = modIntegrations.GetProperty("IsConvenientChestsInstalled", BindingFlags.Public | BindingFlags.Static)?.GetSetMethod(nonPublic: true)
                ?? throw new MissingMethodException("ModIntegrations.IsConvenientChestsInstalled setter");

            apiField.SetValue(null, this.bridge);
            setInstalled.Invoke(null, new object[] { true });

            if (logResult)
            {
                string version = this.Helper.ModRegistry.Get(InventoryModId)?.Manifest.Version.ToString() ?? "?";
                this.Monitor.Log($"Linked Convenient Inventory {version} to the chest categories of Convenient Chests. The Quick Stack button now follows chest categories.", LogLevel.Info);
            }
        }
        catch (Exception ex)
        {
            this.Monitor.Log("Could not link Convenient Inventory to Convenient Chests. One of them probably changed in an update.\n" + ex, LogLevel.Error);
        }
    }
}
