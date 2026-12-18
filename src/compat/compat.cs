
using System.Collections.Generic;
using System.Runtime.CompilerServices;

using RoR2;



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
}
