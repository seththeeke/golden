using System.Collections.Generic;
using Golden.Core.Ids;

namespace Golden.Core.Equipment
{
    /// <summary>The owned tools and the equipped one.</summary>
    public sealed class LoadoutState
    {
        private readonly HashSet<EquipmentId> _owned;

        internal LoadoutState(IEnumerable<EquipmentId> owned, EquipmentId equipped)
        {
            _owned = new HashSet<EquipmentId>(owned);
            Equipped = equipped;
        }

        /// <summary>Every owned tool.</summary>
        public IReadOnlyCollection<EquipmentId> Owned => _owned;

        /// <summary>The equipped tool; always owned.</summary>
        public EquipmentId Equipped { get; internal set; }

        internal bool Add(EquipmentId id) => _owned.Add(id);

        internal int RemoveWhere(System.Predicate<EquipmentId> match) => _owned.RemoveWhere(match);

        internal bool Contains(EquipmentId id) => _owned.Contains(id);
    }
}
