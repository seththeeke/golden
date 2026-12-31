using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Events;
using Golden.Core.Ids;
using Golden.Core.State;

namespace Golden.Core.Equipment
{
    /// <summary>Owning and equipping tools (docs/specs/05-collection-and-equipment.md section 3.1).</summary>
    public sealed class Loadout
    {
        private readonly GameDefinition _definition;
        private readonly LoadoutState _state;
        private readonly IGameEvents _events;
        private readonly List<EquipmentDefinition> _ownedInTierOrder = new List<EquipmentDefinition>();

        /// <summary>Creates the loadout over the state's owned tools.</summary>
        public Loadout(GameDefinition definition, GameState state, IGameEvents events)
        {
            _definition = definition;
            _state = state.Loadout;
            _events = events;
            RebuildOrder();
        }

        /// <summary>Raised after the equipped tool changes, before <see cref="EquipmentEquipped"/> is published.</summary>
        public event Action? EquippedChanged;

        /// <summary>The equipped tool.</summary>
        public EquipmentDefinition Equipped => _definition.Equipment[_state.Equipped];

        /// <summary>Owned tools by tier, then id.</summary>
        public IReadOnlyList<EquipmentDefinition> OwnedInTierOrder => _ownedInTierOrder;

        /// <summary>True when <paramref name="id"/> is owned.</summary>
        public bool Owns(EquipmentId id) => _state.Contains(id);

        /// <summary>Equips an owned tool (rule 3.1.2).</summary>
        public EquipResult Equip(EquipmentId id)
        {
            if (!Owns(id))
            {
                return EquipResult.NOT_OWNED;
            }

            if (_state.Equipped == id)
            {
                return EquipResult.ALREADY_EQUIPPED;
            }

            _state.Equipped = id;
            EquippedChanged?.Invoke();
            _events.Publish(new EquipmentEquipped(id));
            return EquipResult.EQUIPPED;
        }

        /// <summary>Adds a catalog tool to owned and equips it; throws <see cref="KeyNotFoundException"/> for an unknown id.</summary>
        public void Grant(EquipmentId id)
        {
            if (!_definition.Equipment.Contains(id))
            {
                throw new KeyNotFoundException($"No equipment with id {id}.");
            }

            if (_state.Add(id))
            {
                RebuildOrder();
            }

            Equip(id);
        }

        /// <summary>Grants a utensil and retires every other owned tool that is not zone-clearing (docs/specs/16-equipment-tiers.md rule 3.1.3).</summary>
        public void Upgrade(EquipmentId id)
        {
            if (!_definition.Equipment.TryGet(id, out var tool))
            {
                throw new KeyNotFoundException($"No equipment with id {id}.");
            }

            if (tool.ClearsZone)
            {
                throw new InvalidOperationException($"{id} clears zones and is not a utensil.");
            }

            Grant(id);
            if (_state.RemoveWhere(owned => owned != id && !_definition.Equipment[owned].ClearsZone) > 0)
            {
                RebuildOrder();
            }
        }

        /// <summary>Equips the owned tool of tier <paramref name="tier"/>.</summary>
        public EquipResult EquipSlot(int tier)
        {
            foreach (var tool in _ownedInTierOrder)
            {
                if (tool.Tier == tier)
                {
                    return Equip(tool.Id);
                }
            }

            return EquipResult.NOT_OWNED;
        }

        /// <summary>Equips the next owned tool in tier order, wrapping around.</summary>
        public EquipResult EquipNext() => Step(1);

        /// <summary>Equips the previous owned tool in tier order, wrapping around.</summary>
        public EquipResult EquipPrevious() => Step(-1);

        private EquipResult Step(int direction)
        {
            var count = _ownedInTierOrder.Count;
            var index = _ownedInTierOrder.FindIndex(tool => tool.Id == _state.Equipped);
            return Equip(_ownedInTierOrder[(index + direction + count) % count].Id);
        }

        private void RebuildOrder()
        {
            _ownedInTierOrder.Clear();
            foreach (var id in _state.Owned)
            {
                _ownedInTierOrder.Add(_definition.Equipment[id]);
            }

            _ownedInTierOrder.Sort((a, b) => a.Tier != b.Tier ? a.Tier.CompareTo(b.Tier) : a.Id.CompareTo(b.Id));
        }
    }
}
