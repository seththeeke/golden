using UnityEngine;

namespace Golden.Runtime.Collection
{
    /// <summary>The physical body of one thrown black hole; forwards its first collision to the launcher that threw it (docs/specs/16-equipment-tiers.md rule 3.6.2).</summary>
    public sealed class BlackHoleBody : MonoBehaviour
    {
        private BlackHoleLauncher? _owner;

        /// <summary>The id of the simulation body this object stands for.</summary>
        public int Id { get; private set; }

        /// <summary>Ties the body to its launcher and simulation id.</summary>
        internal void Attach(BlackHoleLauncher owner, int id)
        {
            _owner = owner;
            Id = id;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_owner != null)
            {
                _owner.BodyHit(Id, collision);
            }
        }
    }
}
