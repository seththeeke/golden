using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Golden.Runtime.Architecture
{
    /// <summary>
    /// One room's shell: its id, its interior bounds from the floor corner to the ceiling corner, and the length of its outline open to
    /// another room with no wall (docs/specs/23-house-graybox.md rule 3.22.2). The ceiling height is <see cref="InteriorMax"/>'s y.
    /// </summary>
    public sealed class RoomAuthoring : MonoBehaviour
    {
        [SerializeField] private string roomId = "";
        [SerializeField] private Vector3 interiorMin;
        [SerializeField] private Vector3 interiorMax;
        [SerializeField] private float openLength;

        /// <summary>The id of the room.</summary>
        public string RoomId => roomId;

        /// <summary>The interior's lowest corner, on the floor.</summary>
        public Vector3 InteriorMin => interiorMin;

        /// <summary>The interior's highest corner, at the ceiling.</summary>
        public Vector3 InteriorMax => interiorMax;

        /// <summary>The length of the interior's outline that is an open passage with no wall, such as the entry's side on the Great Room.</summary>
        public float OpenLength => openLength;

        /// <summary>The length of wall around the floor: the interior's outline less <see cref="OpenLength"/>.</summary>
        public float Perimeter => (2f * ((interiorMax.x - interiorMin.x) + (interiorMax.z - interiorMin.z))) - openLength;

        /// <summary>Sets every field; for tests and the builders.</summary>
        internal void Configure(string room, Vector3 min, Vector3 max, float open = 0f)
        {
            roomId = room;
            interiorMin = min;
            interiorMax = max;
            openLength = open;
        }

        /// <summary>
        /// Rule 3.22.3: the share of <see cref="Perimeter"/> covered by the runs of <paramref name="kind"/> naming this room, each run
        /// measured by its length, its world scale along local x (a baseboard box and the 1 m crown mesh are both scaled along x).
        /// </summary>
        internal float Coverage(IEnumerable<TrimAuthoring> runs, TrimKind kind)
        {
            var perimeter = Perimeter;
            if (perimeter <= 0f)
            {
                return 0f;
            }

            return runs.Where(run => run.Kind == kind && run.RoomId == roomId).Sum(run => run.transform.lossyScale.x) / perimeter;
        }
    }
}
