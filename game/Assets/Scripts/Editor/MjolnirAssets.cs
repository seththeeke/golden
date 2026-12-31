using Golden.Config;
using Golden.Core.Equipment;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Writes the Mjolnir equipment and offer assets and lists them in the playground and house balance profiles (docs/specs/05-collection-and-equipment.md section 5, docs/specs/08-pantry-and-upgrades.md section 5).</summary>
    public static class MjolnirAssets
    {
        /// <summary>The Mjolnir equipment asset.</summary>
        public const string EquipmentPath = "Assets/Config/Catalog/Equipment/Mjolnir.asset";

        /// <summary>The Mjolnir dev-only offer asset.</summary>
        public const string OfferPath = "Assets/Config/Catalog/Market/BuyMjolnir.asset";

        private const string Description = "Dev only. One strike clears a whole pile.";

        /// <summary>The balance profiles that list Mjolnir; the house rebuild copies the playground's (docs/specs/23-house-graybox.md rule 3.6.2).</summary>
        private static string[] BalancePaths => new[]
        {
            "Assets/Config/Playground/PlaygroundBalance.asset",
            "Assets/Config/House/HouseBalance.asset",
        };

        /// <summary>Menu Golden/Build Mjolnir Assets: writes both assets, adds them to each balance profile once and sets the development price to 1 coin.</summary>
        [MenuItem("Golden/Build Mjolnir Assets")]
        public static void Build()
        {
            var tool = AssetAt<EquipmentConfig>(EquipmentPath);
            var so = new SerializedObject(tool);
            so.FindProperty("equipmentId").stringValue = "mjolnir";
            so.FindProperty("displayName").stringValue = "Mjolnir";
            so.FindProperty("description").stringValue = Description;
            so.FindProperty("tier").intValue = 10;
            so.FindProperty("targeting").enumValueIndex = (int)Targeting.TARGETED;
            so.FindProperty("activation").enumValueIndex = (int)Activation.CLICK;
            so.FindProperty("amountPerUse").floatValue = 0f;
            so.FindProperty("ratePerSecond").floatValue = 0f;
            so.FindProperty("range").floatValue = 6f;
            so.FindProperty("radius").floatValue = 0f;
            so.FindProperty("cooldown").floatValue = 0f;
            so.FindProperty("clearsZone").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(tool);

            var offer = AssetAt<EquipmentOfferConfig>(OfferPath);
            so = new SerializedObject(offer);
            so.FindProperty("offerId").stringValue = "mjolnir";
            so.FindProperty("displayName").stringValue = "Mjolnir";
            so.FindProperty("description").stringValue = Description;
            so.FindProperty("category").stringValue = "Utensils";
            so.FindProperty("displayOrder").intValue = 0;
            var costs = so.FindProperty("costs");
            costs.arraySize = 1;
            costs.GetArrayElementAtIndex(0).intValue = 0;
            so.FindProperty("prerequisites").arraySize = 0;
            so.FindProperty("devOnly").boolValue = true;
            so.FindProperty("equipment").objectReferenceValue = tool;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(offer);

            foreach (var path in BalancePaths)
            {
                var balance = AssetDatabase.LoadAssetAtPath<BalanceProfile>(path);
                if (balance == null)
                {
                    continue;
                }

                so = new SerializedObject(balance);
                Append(so.FindProperty("equipment"), tool);
                Append(so.FindProperty("market"), offer);
                so.FindProperty("devMarketPriceCoins").intValue = 1;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(balance);
            }

            AssetDatabase.SaveAssets();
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
    }
}
