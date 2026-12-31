using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using AdvancedStashSorting.Sorting;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.Communications;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using Grid = EFT.InventoryLogic.Grid;

namespace AdvancedStashSorting.Patches;

public class SortPreparationPatch : ModulePatch
{
    internal static bool HandledSort;

    protected override MethodBase GetTargetMethod()
    {
        return AccessTools.Method(typeof(GridSortPanel), nameof(GridSortPanel.Sort));
    }

    [PatchPrefix]
    [HarmonyPriority(Priority.First)]
    public static bool Prefix(GridSortPanel __instance)
    {
        CompoundItem item = __instance._item;
        InventoryController controller = __instance._controller;
        HandledSort = false;

        if (!IsInventorySortPanel(__instance, item))
            return true;

        AmmoCategoryCatalog.Refresh();
        bool foldingEnabled = SortSettings.FoldingEnabled;
        bool stackingEnabled = SortSettings.StackingEnabled;
        bool nestingEnabled = SortSettings.NestingEnabled;
        bool hasCriteria = SortSettings.HasEnabledCriterion();

        if (SortInterceptionPolicy.ShouldRunOriginal(
                hasCriteria,
                foldingEnabled,
                stackingEnabled,
                nestingEnabled,
                out HandledSort)) return true;

        SortConfiguration sortConfiguration = hasCriteria
            ? SortConfiguration.Capture(IsMainStash(item, controller))
            : SortConfiguration.Empty;
        PreparationSettings settings = new(
            foldingEnabled,
            stackingEnabled,
            nestingEnabled,
            SortSettings.RecursiveNestingEnabled,
            sortConfiguration);
        _ = Sort(__instance, item, controller, settings);

        return false;
    }

    internal static bool IsInventorySortPanel(GridSortPanel panel, CompoundItem compoundItem)
    {
        if (panel == null || compoundItem == null) return false;

        ItemContext itemContext = null;
        SimpleStashPanel stashPanel = panel.GetComponentInParent<SimpleStashPanel>();

        if (stashPanel != null)
        {
            itemContext = stashPanel._itemContext;
        }
        else
        {
            GridWindow gridWindow = panel.GetComponentInParent<GridWindow>();
            if (gridWindow != null) itemContext = gridWindow._itemContext;
        }

        if (itemContext == null ||
            itemContext.ViewType is not EItemViewType.Inventory and not EItemViewType.InventoryDuringMatching)
            return false;

        return compoundItem is Stash || ContainerNesting.IsInStash(compoundItem);
    }

    private static async Task Sort(GridSortPanel panel, CompoundItem compoundItem,
        InventoryController inventoryController, PreparationSettings settings)
    {
        bool progressStarted = false;

        try
        {
            panel.ChangeProgress(true);
            progressStarted = true;

            Error error = settings.HasPreparation
                ? await ValidatePreparation(compoundItem, inventoryController, settings)
                : null;

            if (error == null && settings.FoldingEnabled)
                error = await FoldItems(compoundItem, inventoryController, null, true);

            if (error == null && settings.StackingEnabled)
                error = await StackItems(compoundItem, inventoryController, null, true);

            if (error == null && settings.NestingEnabled)
                error = await ContainerNesting.MoveItems(compoundItem, inventoryController, null, true,
                    settings.RecursiveNestingEnabled);

            if (error == null && settings.SortConfiguration.HasCriteria)
            {
                OperationResult<ApplySortItemsPositionResult> operation =
                    BuildSortOperation(compoundItem, inventoryController, settings.SortConfiguration);

                if (operation.Failed)
                {
                    error = operation.Error;
                }
                else
                {
                    IResult result = await inventoryController.TryRunNetworkTransaction(operation).AsManaged();

                    if (result.Failed) error = new StringError(result.Error);
                }
            }

            DisplayError(error);
        }
        catch (Exception exception)
        {
            Plugin.LogSource?.LogError($"Sort preparation failed: {exception}");
        }
        finally
        {
            if (progressStarted && panel != null)
                try
                {
                    panel.ChangeProgress(false);
                }
                catch (Exception exception)
                {
                    Plugin.LogSource?.LogError($"Failed to stop sort progress: {exception}");
                }
        }
    }

    private static async Task<Error> ValidatePreparation(CompoundItem compoundItem,
        InventoryController inventoryController, PreparationSettings settings)
    {
        List<IOperationResult> operations = [];
        List<(Item Item, bool SpawnedInSession)> stackStates = [];
        Error error = null;
        bool restored;

        try
        {
            if (settings.FoldingEnabled) error = await FoldItems(compoundItem, inventoryController, operations, false);

            if (error == null && settings.StackingEnabled)
            {
                foreach (Grid grid in compoundItem.Grids)
                foreach (Item item in grid.Items)
                    if (IsStackCandidate(item))
                        stackStates.Add((item, item.SpawnedInSession));

                error = await StackItems(compoundItem, inventoryController, operations, false);
            }

            if (error == null && settings.NestingEnabled)
                error = await ContainerNesting.MoveItems(compoundItem, inventoryController, operations, false,
                    settings.RecursiveNestingEnabled);

            if (error == null && settings.SortConfiguration.HasCriteria)
            {
                OperationResult<ApplySortItemsPositionResult> sortOperation =
                    BuildSortOperation(compoundItem, inventoryController, settings.SortConfiguration);
                if (sortOperation.Failed) error = sortOperation.Error;
            }
        }
        finally
        {
            restored = StashItemSorter.TryRollBack(operations, static operation => operation.RollBack());
            restored &= StashItemSorter.TryRollBack(stackStates, static state =>
            {
                if (state.Item.SpawnedInSession != state.SpawnedInSession)
                    state.Item.SpawnedInSession = state.SpawnedInSession;
            });
        }

        if (!restored && error == null) return new AutomaticSortFailedError(compoundItem);
        return error;
    }

    private static bool IsMainStash(CompoundItem compoundItem, InventoryController inventoryController)
    {
        return inventoryController?.Inventory?.Stash == compoundItem;
    }

    private static OperationResult<ApplySortItemsPositionResult> BuildSortOperation(CompoundItem compoundItem,
        InventoryController inventoryController, SortConfiguration configuration)
    {
        if (compoundItem.Grids.Length == 1 && configuration.CompactSortingEnabled)
            return StashItemSorter.Sort(compoundItem, inventoryController, configuration);

        return StashItemSorter.SortVanilla(compoundItem, inventoryController, configuration);
    }

    private static async Task<Error> FoldItems(CompoundItem compoundItem, InventoryController inventoryController,
        List<IOperationResult> stagedOperations, bool runNetworkTransactions)
    {
        List<Item> items = GetGridItems(compoundItem);

        for (int i = 0; i < items.Count; i++)
        {
            Item item = items[i];

            if (item.PinLockState != EItemPinLockState.Free || !ItemManipulator.CanFold(item, out FoldableComponent foldable) ||
                foldable.Folded || HasContents(item) || ContainerCategorySettings.HasSelection(item.Id)) continue;

            OperationResult<FoldResult> operation = ItemManipulator.Fold(foldable, true, runNetworkTransactions);

            if (operation.Failed) return operation.Error;

            if (!runNetworkTransactions)
            {
                stagedOperations.Add(operation.Value);
                continue;
            }

            IResult result = await inventoryController.TryRunNetworkTransaction(operation).AsManaged();

            if (result.Failed) return new StringError(result.Error);
        }

        return null;
    }

    private static async Task<Error> StackItems(CompoundItem compoundItem, InventoryController inventoryController,
        List<IOperationResult> stagedOperations, bool runNetworkTransactions)
    {
        Dictionary<string, List<List<Item>>> groupsByTemplate = new(StringComparer.Ordinal);

        foreach (Grid grid in compoundItem.Grids)
        foreach (Item item in grid.Items)
        {
            if (!IsStackCandidate(item)) continue;

            string key = item.StringTemplateId;
            if (!groupsByTemplate.TryGetValue(key, out List<List<Item>> groups))
            {
                groups = [];
                groupsByTemplate[key] = groups;
            }

            List<Item> match = groups.Find(group => item.IsSameItem(group[0]));
            if (match == null) groups.Add([item]);
            else match.Add(item);
        }

        foreach (List<List<Item>> groups in groupsByTemplate.Values)
        foreach (List<Item> group in groups)
        {
            if (group.Count < 2) continue;

            Error error = await StackGroup(group, inventoryController, stagedOperations, runNetworkTransactions);

            if (error != null) return error;
        }

        return null;
    }

    private static bool IsStackCandidate(Item item)
    {
        return item != null && item.StackMaxSize > 1 && item.StackObjectsCount > 0 &&
               item.StackObjectsCount < item.StackMaxSize && item.PinLockState == EItemPinLockState.Free &&
               item.Owner != null;
    }

    private static async Task<Error> StackGroup(List<Item> group, InventoryController inventoryController,
        List<IOperationResult> stagedOperations, bool runNetworkTransactions)
    {
        while (group.Count > 1)
        {
            Item target = null;
            foreach (Item item in group)
                if (IsStackCandidate(item) && (target == null || item.StackObjectsCount > target.StackObjectsCount))
                    target = item;

            if (target == null) break;

            Item source = null;
            foreach (Item item in group)
            {
                if (item == target || !IsStackCandidate(item)) continue;
                if (source != null && item.StackObjectsCount >= source.StackObjectsCount) continue;
                if (item.IsSameItem(target)) source = item;
            }

            if (source == null)
            {
                group.Remove(target);
                continue;
            }

            int targetCount = target.StackObjectsCount;
            int sourceCount = source.StackObjectsCount;
            OperationResult<ITransferOrMergeResult> operation =
                TransferStack(source, target, inventoryController, runNetworkTransactions);

            if (operation.Failed) return operation.Error;

            if (!runNetworkTransactions)
            {
                stagedOperations.Add(operation.Value);
            }
            else
            {
                var transaction = inventoryController.TryRunNetworkTransaction(operation);
                if (transaction == null) return new StringError("Missing stack transaction");

                IResult result = await transaction.AsManaged();
                if (result == null || result.Failed) return new StringError(result?.Error ?? "Missing stack transaction result");
            }

            if (target.StackObjectsCount == targetCount && source.StackObjectsCount == sourceCount)
            {
#if DEBUG
                Plugin.LogSource?.LogWarning($"Stack operation completed without changing item {source.TemplateId}.");
#endif
                return null;
            }
        }

        return null;
    }
    
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static OperationResult<ITransferOrMergeResult> TransferStack(Item source, Item target,
        InventoryController inventoryController, bool simulate)
    {
        return ItemManipulator.TransferOrMerge(source, target, inventoryController, simulate);
    }

    private static bool HasContents(Item item)
    {
        if (item is not CompoundItem compoundItem) return false;

        for (int i = 0; i < compoundItem.Grids.Length; i++)
        {
            foreach (Item _ in compoundItem.Grids[i].Items)
                return true;
        }

        return false;
    }

    private static List<Item> GetGridItems(CompoundItem compoundItem)
    {
        List<Item> items = [];

        foreach (Grid grid in compoundItem.Grids)
        foreach (Item item in grid.Items)
            items.Add(item);

        return items;
    }

    private static void DisplayError(Error error)
    {
        if (error == null) return;

        if (error is InventoryError inventoryError)
        {
            NotificationManager.DisplayWarningNotification(inventoryError.GetLocalizedDescription());
            return;
        }

        Debug.LogError(error);
    }

    private readonly struct PreparationSettings(
        bool foldingEnabled,
        bool stackingEnabled,
        bool nestingEnabled,
        bool recursiveNestingEnabled,
        SortConfiguration sortConfiguration)
    {
        public bool FoldingEnabled { get; } = foldingEnabled;
        public bool StackingEnabled { get; } = stackingEnabled;
        public bool NestingEnabled { get; } = nestingEnabled;
        public bool RecursiveNestingEnabled { get; } = recursiveNestingEnabled;

        public SortConfiguration SortConfiguration { get; } =
            sortConfiguration ?? throw new ArgumentNullException(nameof(sortConfiguration));

        public bool HasPreparation => FoldingEnabled || StackingEnabled || NestingEnabled;
    }
}
