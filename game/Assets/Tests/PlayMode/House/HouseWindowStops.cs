using NUnit.Framework;
using UnityEngine;

namespace Golden.Runtime.Tests.House
{
    /// <summary>The check every house window test shares: the window's stop of docs/specs/23-house-graybox.md rule 3.4.4.</summary>
    internal static class HouseWindowStops
    {
        private const float Tolerance = 0.01f;

        /// <summary>
        /// Asserts that <paramref name="window"/>'s only collider is its <c>Opening</c> stop, a solid box on layer Environment covering
        /// the glass's <paramref name="glass"/> bounds through the wall's depth.
        /// </summary>
        internal static void AssertStop(GameObject window, Bounds glass)
        {
            var colliders = window.GetComponentsInChildren<Collider>();
            Assert.AreEqual(1, colliders.Length, $"{window.name} holds {colliders.Length} colliders");
            var stop = colliders[0];
            Assert.AreEqual("Opening", stop.name, $"{window.name}'s collider");
            Assert.IsFalse(stop.isTrigger, $"{window.name}'s stop is a trigger");
            Assert.AreEqual(LayerMask.NameToLayer("Environment"), stop.gameObject.layer, $"{window.name}'s stop layer");
            var bounds = stop.bounds;
            Assert.LessOrEqual(bounds.min.x, glass.min.x + Tolerance, $"{window.name}'s stop west edge: {bounds}");
            Assert.GreaterOrEqual(bounds.max.x, glass.max.x - Tolerance, $"{window.name}'s stop east edge: {bounds}");
            Assert.LessOrEqual(bounds.min.y, glass.min.y + Tolerance, $"{window.name}'s stop sill: {bounds}");
            Assert.GreaterOrEqual(bounds.max.y, glass.max.y - Tolerance, $"{window.name}'s stop head: {bounds}");
            Assert.GreaterOrEqual(bounds.size.z, 0.19f, $"{window.name}'s stop depth: {bounds}");
        }
    }
}
