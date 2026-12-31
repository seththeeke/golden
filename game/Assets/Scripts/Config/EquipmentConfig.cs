using Golden.Core.Equipment;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One tool (docs/specs/05-collection-and-equipment.md section 5).</summary>
    [CreateAssetMenu(menuName = "Golden/Equipment Config")]
    public sealed class EquipmentConfig : ScriptableObject
    {
        [SerializeField] private string equipmentId = "";
        [SerializeField] private string displayName = "";
        [SerializeField, TextArea] private string description = "";
        [SerializeField] private int tier;
        [SerializeField] private Targeting targeting;
        [SerializeField] private Activation activation;
        [SerializeField] private float amountPerUse;
        [SerializeField] private float ratePerSecond;
        [SerializeField] private float range;
        [SerializeField] private float radius;
        [SerializeField] private float cooldown;
        [SerializeField] private bool clearsZone;
        [SerializeField] private bool banksHair;
        [SerializeField] private int maxActive;
        [SerializeField] private float lifetime;

        /// <summary>The tool's id string.</summary>
        public string EquipmentId => equipmentId;

        /// <summary>The values as a definition; the id must be valid.</summary>
        public EquipmentDefinition ToDefinition() => new EquipmentDefinition(
            new EquipmentId(equipmentId), displayName, description, tier, targeting, activation,
            Exact.Of(amountPerUse), Exact.Of(ratePerSecond), Exact.Of(range), Exact.Of(radius), Exact.Of(cooldown), clearsZone,
            banksHair, maxActive, Exact.Of(lifetime));

        /// <summary>Sets every field from <paramref name="values"/>; for tests and asset builders.</summary>
        internal void Configure(EquipmentDefinition values) => Configure(
            values.Id.Value, values.DisplayName, values.Description, values.Tier, values.Targeting, values.Activation,
            (float)values.BaseAmountPerUse, (float)values.BaseRatePerSecond, (float)values.BaseRangeMeters, (float)values.BaseRadiusMeters, (float)values.CooldownSeconds, values.ClearsZone,
            values.BanksHair, values.MaxActive, (float)values.LifetimeSeconds);

        /// <summary>Sets every field; for tests and asset builders.</summary>
        internal void Configure(
            string id, string name, string text, int toolTier, Targeting toolTargeting, Activation toolActivation,
            float amount, float rate, float rangeMeters, float radiusMeters, float cooldownSeconds, bool clears = false,
            bool banks = false, int bodies = 0, float lifeSeconds = 0f)
        {
            equipmentId = id;
            displayName = name;
            description = text;
            tier = toolTier;
            targeting = toolTargeting;
            activation = toolActivation;
            amountPerUse = amount;
            ratePerSecond = rate;
            range = rangeMeters;
            radius = radiusMeters;
            cooldown = cooldownSeconds;
            clearsZone = clears;
            banksHair = banks;
            maxActive = bodies;
            lifetime = lifeSeconds;
        }
    }
}
