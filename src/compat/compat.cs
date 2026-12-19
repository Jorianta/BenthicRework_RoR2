
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using RiskOfOptions;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;
using RoR2;
using UnityEngine;
using UnityEngine.AddressableAssets;
using ItemQualities;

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
      
        public static bool tryQualityUpgradeEffect(CharacterMaster characterMaster, List<ItemIndex> itemsCollected)
        {
             return enabled ? _tryQualityUpgradeEffect(characterMaster, itemsCollected) : false;
        }

        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static bool _tryQualityUpgradeEffect(CharacterMaster characterMaster, List<ItemIndex> itemsCollected)
        {
            if (!enabled) return false;

            bool successfulUpgrade = false;

            Inventory inventory = characterMaster.inventory;
            
            int itemsAdded = BenthicRework.ItemsAdded.Value;

            for (int tier = 0; tier < (int)QualityTier.Count; tier++)
            {   
                ItemIndex qualityIdx = QualityCatalog.GetItemIndexOfQuality(DLC1Content.Items.CloverVoid.itemIndex, (QualityTier)tier);
                if (qualityIdx == ItemIndex.None) continue;
                
                int qualityUpgrades = inventory.GetItemCountEffective(qualityIdx)*itemsAdded;
                if(qualityUpgrades == 0) continue;

                Action<Inventory, ItemIndex> effect = getQualityUpgradeEffect((QualityTier)tier);
                successfulUpgrade = successfulUpgrade || BenthicRework.DoUpgradeEffect(qualityUpgrades, characterMaster, itemsCollected, effect);
            }

            return successfulUpgrade;
        }

        // the quality upgrade effect is to add items of benthic's own quality tier
        [MethodImpl(MethodImplOptions.NoInlining | MethodImplOptions.NoOptimization)]
        private static Action<Inventory, ItemIndex> getQualityUpgradeEffect(QualityTier tier)
        {
            return (inventory, item) =>
            {
                int num2 = BenthicRework.ItemsAdded.Value;

                ItemIndex qualityItem = QualityCatalog.GetItemIndexOfQuality(item, tier);

                inventory.GiveItemPermanent(qualityItem, num2);
            };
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
