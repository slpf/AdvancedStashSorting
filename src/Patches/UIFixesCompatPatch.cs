using System;
using System.Reflection;
using BepInEx.Unity.IL2CPP;
using EFT.UI.DragAndDrop;
using SPTushonka.Reflection.Patching;

namespace AdvancedStashSorting.Patches;

internal sealed class UIFixesCompatPatch(MethodInfo target) : ModulePatch
{
    internal const string PluginGuid = "com.tyfon.uifixes";

    internal static void EnableIfAvailable()
    {
        if (!IL2CPPChainloader.Instance.Plugins.TryGetValue(PluginGuid, out var plugin) ||
            plugin.Instance is not BasePlugin instance) return;

        try
        {
            Type patchType = instance.GetType().Assembly.GetType("UIFixes.SortPatches+StackFirstPatch");
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic |
                                       BindingFlags.DeclaredOnly | BindingFlags.ExactBinding;
            MethodInfo prefix = patchType?.GetMethod("Prefix", flags, [typeof(GridSortPanel)]);
            if (prefix?.ReturnType != typeof(bool) || prefix.ContainsGenericParameters)
            {
                Plugin.LogSource?.LogWarning("Unsupported UI Fixes StackFirstPatch signature. Sort integration disabled.");
                return;
            }

            new UIFixesCompatPatch(prefix).Enable();
        }
        catch (Exception exception)
        {
            Plugin.LogSource?.LogWarning($"Failed to enable UI Fixes sort integration: {exception}");
        }
    }

    protected override MethodBase GetTargetMethod() => target;

    [PatchPrefix]
    private static bool Prefix()
    {
        return !SortPreparationPatch.HandledSort;
    }
}
