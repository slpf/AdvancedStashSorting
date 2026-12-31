using System;
using System.Collections.Generic;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Type = Il2CppSystem.Type;

namespace AdvancedStashSorting.Sorting;

internal static class AmmoCaliberResolver
{
    private static readonly Dictionary<string, string> CaliberByTemplate = new(StringComparer.Ordinal);
    private static readonly List<(MongoID Id, Type ItemType, string Caliber)> AmmoTemplates = new();
    private static ItemFactory _factory;
    private static int _catalogVersion = -1;

    public static string GetCaliber(AmmoBoxTemplate template)
    {
        if (template?.StackSlots == null || template.StackSlots.Length == 0 || template.StackSlots[0] == null ||
            !Singleton<ItemFactory>.Instantiated)
            return null;

        ItemFactory factory = Singleton<ItemFactory>.Instance;

        if (factory.ItemTemplates == null || factory.ItemTemplates.Count == 0) return null;

        int catalogVersion = AmmoCategoryCatalog.Version;

        if (_factory != factory || _catalogVersion != catalogVersion)
        {
            CaliberByTemplate.Clear();
            IndexAmmo(factory.ItemTemplates);
            _factory = factory;
            _catalogVersion = catalogVersion;
        }

        string id = template._id.ToString();
        if (CaliberByTemplate.TryGetValue(id, out string cached)) return cached;

        string caliber = ResolveCaliber(template.StackSlots[0].Filters);
        CaliberByTemplate[id] = caliber;
        return caliber;
    }

    private static void IndexAmmo(JsonType.ItemTemplates templates)
    {
        AmmoTemplates.Clear();

        foreach (var entry in templates)
        {
            if (entry.Value is not AmmoTemplate { _type: NodeType.Item } ammoTemplate) continue;

            Type itemType = Il2CppType.Of<Ammo>();
            var parentId = ammoTemplate.ParentId;

            if (parentId?.HasValue == true && JsonTypes.TypeTable.TryGetValue(parentId.Value.ToString(), out var mappedType))
                itemType = mappedType;

            AmmoTemplates.Add((entry.Key, itemType, ammoTemplate.Caliber));
        }
    }

    private static string ResolveCaliber(Il2CppReferenceArray<ItemFilter> filters)
    {
        string caliber = null;
        foreach (var ammo in AmmoTemplates)
        {
            if (!Accepts(filters, ammo.Id, ammo.ItemType)) continue;
            if (string.IsNullOrWhiteSpace(ammo.Caliber)) return null;
            if (caliber != null && !string.Equals(caliber, ammo.Caliber, StringComparison.Ordinal)) return null;

            caliber = ammo.Caliber;
        }

        return caliber;
    }

    private static bool Accepts(Il2CppReferenceArray<ItemFilter> filters, MongoID templateId, Type itemType)
    {
        if (filters == null || filters.Length == 0) return true;

        foreach (ItemFilter filter in filters)
            if (filter == null || !Matches(filter.Filter, templateId, itemType) ||
                Matches(filter.ExcludedFilter, templateId, itemType))
                return false;

        return true;
    }

    private static bool Matches(Il2CppReferenceArray<MongoID> nodes, MongoID templateId, Type itemType)
    {
        if (nodes == null || nodes.Length == 0) return false;

        foreach (MongoID node in nodes)
            if (node == templateId || JsonTypes.TypeTable.TryGetValue(node.ToString(), out var allowedType) &&
                allowedType.IsAssignableFrom(itemType))
                return true;

        return false;
    }
}
