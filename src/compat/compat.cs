
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using RiskOfOptions;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace BenthicRework.compat
{
    public static class QualityModCompatibility
    {
        private static bool? _enabled;

        public static bool enabled
        {
            get
            {
                if (_enabled == null)
                {
                    _enabled = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.Goorakh.ItemQualities");
                }
                return (bool)_enabled;
            }
        }

        public static bool IsBenthicBloom(ItemIndex item)
        {
            if (item == DLC1Content.Items.CloverVoid.itemIndex) return true;
            return enabled && _IsBenthicBloomQuality(item);
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool _IsBenthicBloomQuality(ItemIndex item)
        {
            for (int tier = 0; tier < (int)ItemQualities.QualityTier.Count; tier++)
            {
                if (ItemQualities.QualityCatalog.GetItemIndexOfQuality(DLC1Content.Items.CloverVoid.itemIndex, (ItemQualities.QualityTier)tier) == item) return true;
            }
            return false;
        }

        public static int TotalBenthicCopies(Inventory inventory, int vanillaCount)
        {
            return enabled ? _TotalBenthicCopies(inventory) : vanillaCount;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static int _TotalBenthicCopies(Inventory inventory)
        {
            int total = 0;
            for (int tier = 0; tier < (int)ItemQualities.QualityTier.Count; tier++)
            {
                ItemIndex idx = ItemQualities.QualityCatalog.GetItemIndexOfQuality(DLC1Content.Items.CloverVoid.itemIndex, (ItemQualities.QualityTier)tier);
                if (idx != ItemIndex.None) total += inventory.GetItemCountEffective(idx);
            }
            return total;
        }
    }

    public static class RiskOfOptionsCompat
    {
        private static bool? _enabled;

        public static bool enabled
        {
            get
            {
                if (_enabled == null)
                {
                    _enabled = BepInEx.Bootstrap.Chainloader.PluginInfos.ContainsKey("com.rune580.riskofoptions");
                }
                return (bool)_enabled;
            }
        }

        public static void Register(ConfigEntry<int> stacks, ConfigEntry<int> items,
            ConfigEntry<bool> lunars, ConfigEntry<bool> hexes, ConfigEntry<bool> self)
        {
            if (enabled) _Register(stacks, items, lunars, hexes, self);
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static void _Register(ConfigEntry<int> stacks, ConfigEntry<int> items,
            ConfigEntry<bool> lunars, ConfigEntry<bool> hexes, ConfigEntry<bool> self)
        {
            //Set the max to 100, because only god can judge.
            ModSettingsManager.AddOption(new IntSliderOption(stacks, new IntSliderConfig { min = 0, max = 100 }));
            ModSettingsManager.AddOption(new IntSliderOption(items, new IntSliderConfig { min = 1, max = 100 }));
            ModSettingsManager.AddOption(new CheckBoxOption(lunars));
            ModSettingsManager.AddOption(new CheckBoxOption(hexes));
            ModSettingsManager.AddOption(new CheckBoxOption(self));

            ModSettingsManager.SetModDescription("Braq's Big Beautiful Benthic Bloom Betterer");
            var sprite = Addressables.LoadAssetAsync<Sprite>("RoR2/DLC1/CloverVoid/texCloverVoidIcon.png").WaitForCompletion();
            if (sprite != null) ModSettingsManager.SetModIcon(sprite);
        }
    }
}
