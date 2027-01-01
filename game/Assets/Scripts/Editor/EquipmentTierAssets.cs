using System.Collections.Generic;
using System.IO;
using Golden.Config;
using Golden.Core.Equipment;
using Golden.Core.Market.Offers;
using Golden.Core.Stats;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Writes the utensil line, the five bags and the level upgrades of docs/specs/16-equipment-tiers.md sections 3.4 and 5, lists them in the playground balance, and gives the house its own priced market.</summary>
    public static class EquipmentTierAssets
    {
        /// <summary>The playground's catalog folder for tools.</summary>
        public const string EquipmentFolder = "Assets/Config/Catalog/Equipment";

        /// <summary>The playground's catalog folder for offers.</summary>
        public const string MarketFolder = "Assets/Config/Catalog/Market";

        /// <summary>The house's priced offers (rule 3.4.3).</summary>
        public const string HouseMarketFolder = "Assets/Config/House/Market";

        /// <summary>True while the house is tested: every level of every house offer costs 1 coin. The production prices are in docs/production-prices.md and in <see cref="Tools"/> and <see cref="ApplyHouseMarket"/>.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly bool TestPrices = true;

        private const string ContainerFolder = "Assets/Config/Catalog/Containers";
        private const string PlaygroundBalancePath = "Assets/Config/Playground/PlaygroundBalance.asset";
        private const string Utensils = "Utensils";
        private const string Bags = "Bags";
        private const string Upgrades = "Upgrades";
        private const string PortableBinText = "A bigger bin: holds 2500 hair.";
        private const string WheelieBinText = "A bin on wheels: holds 12500 hair.";
        private const string PocketDimensionText = "The biggest bag, a fold in space: holds 62500 hair.";

        /// <summary>The seven new utensils of section 5 and the lint roller they follow, in tier order: asset name, id, name, description, tier, targeting, activation, amount, rate, range, radius, cooldown, banks, max active, lifetime, house cost.</summary>
        private static Tool[] Tools => new[]
        {
            new Tool("LintRoller", "lint-roller", "Lint Roller", "Rolls up hair from every pile under it.", 2, Targeting.AREA, Activation.CLICK, 6, 0, 3f, 0.5f, 0.4f, false, 0, 0, 15),
            new Tool("Broom", "broom", "Broom", "Sweeps every pile under it into the dustpan.", 3, Targeting.AREA, Activation.CLICK, 18, 0, 2.5f, 0.8f, 0.35f, false, 0, 0, 60),
            new Tool("HandVacuum", "hand-vacuum", "Hand Vacuum", "Hold to pull hair from one pile.", 4, Targeting.TARGETED, Activation.HOLD, 0, 144, 2.5f, 0, 0, false, 0, 0, 250),
            new Tool("ShopVacuum", "shop-vacuum", "Shop Vacuum", "Hold to pull hair from every pile in reach.", 5, Targeting.AREA, Activation.HOLD, 0, 432, 3f, 1.2f, 0, false, 0, 0, 900),
            new Tool("ExperimentG1", "experiment-g1", "Experiment G1", "Unstable suction. Mind the sparks.", 6, Targeting.AREA, Activation.HOLD, 0, 1296, 4f, 1.6f, 0, false, 0, 0, 3000),
            new Tool("Furiminator", "furiminator", "Furiminator", "A finished cannon. Its vortex strips a room.", 7, Targeting.AREA, Activation.HOLD, 0, 3888, 5f, 2f, 0, false, 0, 0, 9000),
            new Tool("ParticleObliterator", "particle-obliterator", "Particle Obliterator", "Hair vanishes and coins appear in the bin.", 8, Targeting.AREA, Activation.HOLD, 0, 11664, 6f, 2.5f, 0, true, 0, 0, 30000),
            new Tool("PocketBlackHoles", "pocket-black-holes", "Pocket Black Holes", "Throw up to five. Each one eats a room.", 9, Targeting.AREA, Activation.THROW, 0, 34992, 6f, 2f, 0.5f, true, 5, 10f, 150000),
        };

        /// <summary>Menu Golden/Build Equipment Tier Assets: writes every asset and lists the playground's in its balance. The house market is written by <see cref="ApplyHouseMarket"/> during the house rebuild.</summary>
        [MenuItem("Golden/Build Equipment Tier Assets")]
        public static void Build()
        {
            Directory.CreateDirectory(HouseMarketFolder);
            var tools = new List<EquipmentConfig>();
            foreach (var tool in Tools)
            {
                tools.Add(WriteTool(tool));
            }

            Bag("SmallBag", "small-bag", "Phanny Pack", 1, 100);
            Bag("LaundrySack", "laundry-sack", "Backpack", 2, 500);
            var bin = Bag("PortableBin", "portable-bin", "Portable Bin", 3, 2500);
            var wheelie = Bag("WheelieBin", "wheelie-bin", "Wheelie Bin", 4, 12500);
            var pocket = Bag("PocketDimension", "pocket-dimension", "Pocket Dimension", 5, 62500);

            var playgroundOffers = new List<MarketOfferConfig>();
            MarketOfferConfig? previous = null;
            for (var i = 0; i < Tools.Length; i++)
            {
                var tool = Tools[i];
                var order = i == 0 ? 1 : 10 + i;
                var offer = UtensilOffer($"{MarketFolder}/Buy{tool.Asset}.asset", tool, tools[i], order, 1, previous);
                playgroundOffers.Add(offer);
                previous = offer;
            }

            var sack = AssetDatabase.LoadAssetAtPath<ContainerOfferConfig>($"{MarketFolder}/BuyLaundrySack.asset");
            if (sack != null)
            {
                WriteCommon(sack, "laundry-sack", "Backpack", "A bigger bag: holds 500 hair.", Bags, 2, new[] { 1 }, null);
            }

            var buyBin = BagOffer($"{MarketFolder}/BuyPortableBin.asset", "portable-bin", "Portable Bin", PortableBinText, 20, 1, bin, sack);
            var buyWheelie = BagOffer($"{MarketFolder}/BuyWheelieBin.asset", "wheelie-bin", "Wheelie Bin", WheelieBinText, 21, 1, wheelie, buyBin);
            playgroundOffers.Add(buyBin);
            playgroundOffers.Add(buyWheelie);
            playgroundOffers.Add(BagOffer($"{MarketFolder}/BuyPocketDimension.asset", "pocket-dimension", "Pocket Dimension", PocketDimensionText, 22, 1, pocket, buyWheelie));

            var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>(PlaygroundBalancePath);
            if (balance != null)
            {
                var so = new SerializedObject(balance);
                foreach (var tool in tools)
                {
                    Append(so.FindProperty("equipment"), tool);
                }

                Append(so.FindProperty("containers"), bin);
                Append(so.FindProperty("containers"), wheelie);
                Append(so.FindProperty("containers"), pocket);
                foreach (var offer in playgroundOffers)
                {
                    Append(so.FindProperty("market"), offer);
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(balance);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Replaces <paramref name="balance"/>'s market with the house offers of rule 3.4.3 and the dev-only Mjolnir offer, writing the house offers first.</summary>
        public static void ApplyHouseMarket(BalanceProfile balance)
        {
            Directory.CreateDirectory(HouseMarketFolder);
            var offers = new List<MarketOfferConfig>();
            var mjolnir = AssetDatabase.LoadAssetAtPath<MarketOfferConfig>(MjolnirAssets.OfferPath);
            if (mjolnir != null)
            {
                offers.Add(mjolnir);
            }

            MarketOfferConfig? previous = null;
            for (var i = 0; i < Tools.Length; i++)
            {
                var tool = Tools[i];
                var config = AssetDatabase.LoadAssetAtPath<EquipmentConfig>($"{EquipmentFolder}/{tool.Asset}.asset");
                var offer = UtensilOffer($"{HouseMarketFolder}/Buy{tool.Asset}.asset", tool, config, i + 1, Price(tool.HouseCost), previous);
                offers.Add(offer);
                previous = offer;
            }

            var backpack = BagOffer($"{HouseMarketFolder}/BuyBackpack.asset", "laundry-sack", "Backpack", "A bigger bag: holds 500 hair.", 10, Price(40), AssetDatabase.LoadAssetAtPath<ContainerConfig>($"{ContainerFolder}/LaundrySack.asset"), null);
            offers.Add(backpack);
            var portableBin = BagOffer($"{HouseMarketFolder}/BuyPortableBin.asset", "portable-bin", "Portable Bin", PortableBinText, 11, Price(300), AssetDatabase.LoadAssetAtPath<ContainerConfig>($"{ContainerFolder}/PortableBin.asset"), backpack);
            var wheelieBin = BagOffer($"{HouseMarketFolder}/BuyWheelieBin.asset", "wheelie-bin", "Wheelie Bin", WheelieBinText, 12, Price(1200), AssetDatabase.LoadAssetAtPath<ContainerConfig>($"{ContainerFolder}/WheelieBin.asset"), portableBin);
            offers.Add(portableBin);
            offers.Add(wheelieBin);
            offers.Add(BagOffer($"{HouseMarketFolder}/BuyPocketDimension.asset", "pocket-dimension", "Pocket Dimension", PocketDimensionText, 13, Price(5000), AssetDatabase.LoadAssetAtPath<ContainerConfig>($"{ContainerFolder}/PocketDimension.asset"), wheelieBin));

            var levels = new[] { Price(20), Price(50), Price(120), Price(300), Price(700) };
            offers.Add(LevelOffer("MovementSpeed", "movement-speed", "Movement Speed", "Walk and run faster.", 20, levels, "Move speed", StatId.MOVE_SPEED));
            offers.Add(LevelOffer("CollectionVolume", "collection-volume", "Collection Volume", "Every utensil takes more hair per use and per second.", 21, levels, "Volume", StatId.COLLECTION_RATE));
            offers.Add(LevelOffer("CollectionRange", "collection-range", "Collection Range", "Reach and throw farther.", 22, levels, "Range", StatId.COLLECTION_RANGE));

            var so = new SerializedObject(balance);
            var market = so.FindProperty("market");
            market.arraySize = offers.Count;
            for (var i = 0; i < offers.Count; i++)
            {
                market.GetArrayElementAtIndex(i).objectReferenceValue = offers[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(balance);
        }

        /// <summary>The production price, or 1 coin while <see cref="TestPrices"/> is on.</summary>
        private static int Price(int production) => TestPrices ? 1 : production;

        private static EquipmentConfig WriteTool(Tool tool)
        {
            var asset = AssetAt<EquipmentConfig>($"{EquipmentFolder}/{tool.Asset}.asset");
            var so = new SerializedObject(asset);
            so.FindProperty("equipmentId").stringValue = tool.Id;
            so.FindProperty("displayName").stringValue = tool.Name;
            so.FindProperty("description").stringValue = tool.Description;
            so.FindProperty("tier").intValue = tool.Tier;
            so.FindProperty("targeting").enumValueIndex = (int)tool.Targeting;
            so.FindProperty("activation").enumValueIndex = (int)tool.Activation;
            so.FindProperty("amountPerUse").floatValue = tool.Amount;
            so.FindProperty("ratePerSecond").floatValue = tool.Rate;
            so.FindProperty("range").floatValue = tool.Range;
            so.FindProperty("radius").floatValue = tool.Radius;
            so.FindProperty("cooldown").floatValue = tool.Cooldown;
            so.FindProperty("clearsZone").boolValue = false;
            so.FindProperty("banksHair").boolValue = tool.Banks;
            so.FindProperty("maxActive").intValue = tool.MaxActive;
            so.FindProperty("lifetime").floatValue = tool.Lifetime;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static ContainerConfig Bag(string asset, string id, string name, int tier, float capacity)
        {
            var bag = AssetAt<ContainerConfig>($"{ContainerFolder}/{asset}.asset");
            var so = new SerializedObject(bag);
            so.FindProperty("containerId").stringValue = id;
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("tier").intValue = tier;
            so.FindProperty("capacity").floatValue = capacity;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(bag);
            return bag;
        }

        private static EquipmentOfferConfig UtensilOffer(string path, Tool tool, EquipmentConfig? config, int order, int cost, MarketOfferConfig? previous)
        {
            var offer = AssetAt<EquipmentOfferConfig>(path);
            WriteCommon(offer, tool.Id, tool.Name, tool.Description, Utensils, order, new[] { cost }, previous);
            var so = new SerializedObject(offer);
            so.FindProperty("equipment").objectReferenceValue = config;
            so.FindProperty("retires").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            return offer;
        }

        private static ContainerOfferConfig BagOffer(string path, string id, string name, string description, int order, int cost, ContainerConfig? bag, MarketOfferConfig? previous)
        {
            var offer = AssetAt<ContainerOfferConfig>(path);
            WriteCommon(offer, id, name, description, Bags, order, new[] { cost }, previous);
            var so = new SerializedObject(offer);
            so.FindProperty("container").objectReferenceValue = bag;
            so.ApplyModifiedPropertiesWithoutUndo();
            return offer;
        }

        private static StatUpgradeOfferConfig LevelOffer(string asset, string id, string name, string description, int order, int[] costs, string label, StatId stat)
        {
            var offer = AssetAt<StatUpgradeOfferConfig>($"{HouseMarketFolder}/{asset}.asset");
            WriteCommon(offer, id, name, description, Upgrades, order, costs, null);
            var so = new SerializedObject(offer);
            so.FindProperty("effectLabel").stringValue = label;
            var modifiers = so.FindProperty("modifiers");
            modifiers.arraySize = 1;
            var modifier = modifiers.GetArrayElementAtIndex(0);
            modifier.FindPropertyRelative("stat").enumValueIndex = (int)stat;
            modifier.FindPropertyRelative("kind").enumValueIndex = (int)ModifierKind.PERCENT;
            modifier.FindPropertyRelative("valuePerLevel").floatValue = 0.1f;
            so.FindProperty("scope").objectReferenceValue = null;
            so.ApplyModifiedPropertiesWithoutUndo();
            return offer;
        }

        private static void WriteCommon(MarketOfferConfig offer, string id, string name, string description, string category, int order, int[] costs, MarketOfferConfig? previous)
        {
            var so = new SerializedObject(offer);
            so.FindProperty("offerId").stringValue = id;
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("category").stringValue = category;
            so.FindProperty("displayOrder").intValue = order;
            var levels = so.FindProperty("costs");
            levels.arraySize = costs.Length;
            for (var i = 0; i < costs.Length; i++)
            {
                levels.GetArrayElementAtIndex(i).intValue = costs[i];
            }

            var prerequisites = so.FindProperty("prerequisites");
            prerequisites.arraySize = previous == null ? 0 : 1;
            if (previous != null)
            {
                var entry = prerequisites.GetArrayElementAtIndex(0);
                entry.FindPropertyRelative("offer").objectReferenceValue = previous;
                entry.FindPropertyRelative("minLevel").intValue = 1;
            }

            so.FindProperty("devOnly").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(offer);
        }

        private static T AssetAt<T>(string path)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        /// <summary>Adds <paramref name="item"/> to the end of the object array <paramref name="list"/> unless it is already listed.</summary>
        private static void Append(SerializedProperty list, Object item)
        {
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == item)
                {
                    return;
                }
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = item;
        }

        /// <summary>One utensil row.</summary>
        private sealed class Tool
        {
            public Tool(string asset, string id, string name, string description, int tier, Targeting targeting, Activation activation, float amount, float rate, float range, float radius, float cooldown, bool banks, int maxActive, float lifetime, int houseCost)
            {
                Asset = asset;
                Id = id;
                Name = name;
                Description = description;
                Tier = tier;
                Targeting = targeting;
                Activation = activation;
                Amount = amount;
                Rate = rate;
                Range = range;
                Radius = radius;
                Cooldown = cooldown;
                Banks = banks;
                MaxActive = maxActive;
                Lifetime = lifetime;
                HouseCost = houseCost;
            }

            public string Asset { get; }

            public string Id { get; }

            public string Name { get; }

            public string Description { get; }

            public int Tier { get; }

            public Targeting Targeting { get; }

            public Activation Activation { get; }

            public float Amount { get; }

            public float Rate { get; }

            public float Range { get; }

            public float Radius { get; }

            public float Cooldown { get; }

            public bool Banks { get; }

            public int MaxActive { get; }

            public float Lifetime { get; }

            public int HouseCost { get; }
        }
    }
}
