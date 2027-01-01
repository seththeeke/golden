using System;
using UnityEngine;

namespace Golden.Config
{
    /// <summary>One of Goldie's run routes: a closed loop of floor points (docs/specs/27-final-boss.md rule 3.5.1).</summary>
    [Serializable]
    public sealed class RouteEntry
    {
        [SerializeField] private Vector3[] points = Array.Empty<Vector3>();

        /// <summary>An empty route, for serialization.</summary>
        public RouteEntry()
        {
        }

        /// <summary>A route through <paramref name="routePoints"/>, in order.</summary>
        public RouteEntry(Vector3[] routePoints)
        {
            points = routePoints;
        }

        /// <summary>The loop's points, in order.</summary>
        public Vector3[] Points => points;
    }
}
