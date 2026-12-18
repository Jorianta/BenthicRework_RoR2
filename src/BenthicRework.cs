using BepInEx;
using R2API;
using R2API.Utils;
using RoR2;
using UnityEngine;
using RiskOfOptions;
using MonoMod.Cil;
using Mono.Cecil.Cil;
using System;
using BepInEx.Configuration;
using RiskOfOptions.OptionConfigs;
using RiskOfOptions.Options;



using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using Newtonsoft.Json.Utilities;



namespace BenthicRework
{
    // Hard Dependencies
    [BepInDependency(R2API.LanguageAPI.PluginGUID)]

    // Soft Dependencies
    [BepInDependency("com.Goorakh.ItemQualities", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("com.rune580.riskofoptions", BepInDependency.DependencyFlags.SoftDependency)]

    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [NetworkCompatibility(CompatibilityLevel.NoNeedForSync, VersionStrictness.DifferentModVersionsAreOk)]
    public class BenthicRework : BaseUnityPlugin
    {

        public const string PluginGUID = PluginAuthor + "." + PluginName;
        public const string PluginAuthor = "Braquen";
        public const string PluginName = "Benthic_Rebloomed";
        public const string PluginVersion = "1.1.0";


        public static BepInEx.PluginInfo pluginInfo;
        public static AssetBundle AssetBundle;

        public static ConfigEntry<int> StacksUpgraded;
        public static ConfigEntry<int> ItemsAdded;
        public static ConfigEntry<bool> UpgradeLunars;
        public static ConfigEntry<bool> UpgradeHexes;
        public static ConfigEntry<bool> UpgradeSelf;

        // Prevents free handouts from stages that basically give little to no challenge
        private static readonly HashSet<string> BlacklistedScenes = new HashSet<string>
        {
            "bazaar",
            "computationalexchange",
            "mysteryspace",
            "limbo",
            "goldshores",
            "artifactworld",
            "artifactworld01",
            "artifactworld02",
            "artifactworld03"
        };

        /* I'll let you build these sets how you see fit for your custom blacklist config entries -Shando
        private static readonly HashSet<string> BlacklistedItemTiers = new HashSet<string>
        {
            "Sibylline",
            "Highlander"
        };
        
        private static readonly HashSet<string> BlacklistedItems = new HashSet<string>
        {
            "CloverVoid"
        };
         */

        // public static ConfigEntry<ItemTier[]> CustomBadTiers;
        // public static ConfigEntry<ItemIndex[]> CustomBadItems;

        public void Awake()
        {
            Log.Init(Logger);

            pluginInfo = Info;

            var Config = new ConfigFile(System.IO.Path.Combine(Paths.ConfigPath, "braquen-BenthicRebloomed.cfg"), true);

            StacksUpgraded = Config.Bind("Benthic Stats", "Stacks Upgraded", 3, "Number of stacks each bloom upgrades on stage advance. Setting 0 restores original benthic bloom functionality.");
            ItemsAdded = Config.Bind("Benthic Stats", "Items Granted", 2, "Number of items added to a stack when upgraded. Setting 0 restores original benthic bloom functionality.");

            UpgradeLunars = Config.Bind("Allowed Upgrades", "Allow Lunar Upgrades", false, "When enabled, bloom can grant more stacks of lunar items on stage advance.");
            UpgradeHexes = Config.Bind("Allowed Upgrades", "Allow Hex Upgrades", false, "When enabled, bloom can grant more stacks of hex items on stage advance. Requires the Hallowed Concepts expansion");
            UpgradeSelf = Config.Bind("Allowed Upgrades", "Allow Self Upgrade", false, "When enabled, bloom can grant more stacks of itself on stage advance. Completely unbalanced.");

            // CustomBadTiers = Config.Bind<ItemTier[]>("Allowed Upgrades", "Tier Blacklist", [], "Other Item Tiers Benthic should not upgrade.");
            // CustomBadItems = Config.Bind<ItemIndex[]>("Allowed Upgrades", "Item Blacklists", [], "Other Items Benthic should not upgrade.");

            //Set the max to 100, because only god can judge.
            ModSettingsManager.AddOption(new IntSliderOption(StacksUpgraded,
                new IntSliderConfig { min = 0, max = 100 }));
            ModSettingsManager.AddOption(new IntSliderOption(ItemsAdded,
                new IntSliderConfig { min = 1, max = 100 }));
            ModSettingsManager.AddOption(new CheckBoxOption(UpgradeLunars));
            ModSettingsManager.AddOption(new CheckBoxOption(UpgradeHexes));
            ModSettingsManager.AddOption(new CheckBoxOption(UpgradeSelf));


            ModSettingsManager.SetModDescription("Braq's Big Beautiful Benthic Bloom Betterer");
            var sprite = Addressables.LoadAssetAsync<Sprite>("RoR2/DLC1/CloverVoid/texCloverVoidIcon.png").WaitForCompletion();
            if(sprite != null) ModSettingsManager.SetModIcon(sprite);

            UpdateText();

            //StacksUpgraded.SettingChanged += (obj, args) => UpdateText();
            //ItemsAdded.SettingChanged += (obj, args) => UpdateText();

            IL.RoR2.CharacterMaster.TryCloverVoidUpgrades += CharacterMaster_TryCloverVoidUpgrades;
        }

        private void CharacterMaster_TryCloverVoidUpgrades(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            Log.Debug("Inserting alternate Benthic Bloom functionality");
            try
            {
                int listLoc = -1;

                c.GotoNext(
                MoveType.After,
                x => x.MatchLdloc(out listLoc),
                x => x.MatchLdarg(0),
                x => x.MatchLdfld<CharacterMaster>("cloverVoidRng"),
                x => x.MatchCallOrCallvirt(out var m) && m.Name == "ShuffleList",
                x => x.MatchLdloc(out _)
                );

                //itemcount is on the stack
                c.Emit(OpCodes.Ldarg_0);
                c.Emit(OpCodes.Ldloc, il.Body.Variables[listLoc]);
                c.EmitDelegate(AlternateBenthic);
                //if mod is off, returns the supplied item count and nothing changes. If on, returns 0 and the rest of the code isn't run.

            }
            catch (Exception e) { ErrorHookFailed("Add alternate Benthic Functionality", e); }
        }

        private static int AlternateBenthic(int itemCount, CharacterMaster characterMaster, List<ItemIndex> itemsCollected)
        {
            int num = StacksUpgraded.Value;
            int num2 = ItemsAdded.Value;
            if (num == 0 || num2 == 0) return itemCount;

            SceneDef sceneDef = SceneCatalog.GetSceneDefForCurrentScene();
            if (sceneDef && BlacklistedScenes.Contains(sceneDef.baseSceneName)) return 0;

            bool upSelf = UpgradeSelf.Value;
            bool upLunar = UpgradeLunars.Value;
            bool upHex = UpgradeHexes.Value;
            itemCount = compat.QualityModCompatibility.TotalBenthicCopies(characterMaster.inventory, itemCount);

            int listCount = itemsCollected.Count;
            int upgrades = itemCount * num;

            bool[] wasUpgraded = new bool[listCount];

            int i = 0;
            int j = 0;
            while (i < upgrades)
            {
                if (j >= listCount)
                {
                    if (i == 0)
                    {
                        //no upgradeable items found
                        break;
                    }

                    //back to the first item in the list
                    j = 0;
                    continue;
                }

                ItemIndex item = itemsCollected[j];
                ItemTierDef tierDef = ItemTierCatalog.GetItemTierDef(ItemCatalog.GetItemDef(item).tier); // for the custom item tiers

                ItemTier[] badTiers = [ItemTier.Lunar, ItemTier.NoTier];

                if ((item == DLC1Content.Items.CloverVoid.itemIndex && !upSelf) ||
                    ItemCatalog.GetItemDef(item).tier == ItemTier.Lunar && !upLunar ||
                    ItemCatalog.GetItemDef(item).tier == ItemTier.Hex && !upHex ||
                    ItemCatalog.GetItemDef(item).tier == ItemTier.Page ||
                    ItemCatalog.GetItemDef(item).tier == ItemTier.NoTier ||
                    (tierDef && tierDef.name == "Sibylline") ||
                    (tierDef && tierDef.name == "Highlander") ||
                    characterMaster.inventory.GetItemCountPermanent(item) == 0)
                {
                    //skip this item
                    j++;
                    continue;
                }
                // if(Array.IndexOf(CustomBadItems.Value, item) >= 0 ||
                //    Array.IndexOf(CustomBadTiers.Value, ItemCatalog.GetItemDef(item).tier) >= 0)
                // {
                //     //skip this item
                //     j++;
                //     continue;
                // }


                // compat.QualityModCompatibility.BenthicQualityEffectHandler(characterMaster, )

                wasUpgraded[j] = true;
                characterMaster.inventory.GiveItemPermanent(item, num2);

                i++;
                j++;
            }

            for (int k = 0; k < listCount; k++)
            {
                if (wasUpgraded[k])
                {
                    CharacterMasterNotificationQueue.PushItemNotification(new CharacterMasterNotificationQueue.PushItemNotificationArgs
                    {
                        characterMaster = characterMaster,
                        itemIndex = itemsCollected[k],
                        isTemporary = false,
                        isRental = false
                    });
                }
            }

            if (i > 0 && characterMaster.bodyInstanceObject)
            {
                Util.PlaySound("Play_item_proc_extraLife", characterMaster.bodyInstanceObject);
            }

            //prevents the loop from running, thus negating the rest of the code.
            return 0;
        }

        internal static void ErrorHookFailed(string name, Exception e)
        {
            Log.Error(name + " hook failed: " + e.Message);
        }

        private void UpdateText()
        {
            if(ItemsAdded.Value == 0 || StacksUpgraded.Value == 0) { return; }

            string token = "ITEM_CLOVERVOID_DESC";
            string text = "<style=cIsUtility>Adds " + ItemsAdded.Value +" </style> items to <style=cIsUtility>" + StacksUpgraded.Value + "</style> <style=cStack>(+" + StacksUpgraded.Value + " per stack)</style> item stacks at the <style=cIsUtility>start of each stage</style>. <style=cIsVoid>Corrupts all 57 Leaf Clovers</style>.";
            string token2 = "ITEM_CLOVERVOID_PICKUP";
            string text2 = "Upgrades your item stacks at the start of each stage.";
            ReplaceString(token, text);
            ReplaceString(token2, text2);
        }

        private void ReplaceString(string token, string newtext)
        {
            LanguageAPI.Add(token, newtext);
        }
    }
}

