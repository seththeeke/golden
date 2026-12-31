using System.Collections;
using System.Linq;
using Golden.Runtime.Architecture;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.House
{
    /// <summary>docs/specs/23-house-graybox.md section 8: the arch-topped entry mirror of rule 3.14.4.</summary>
    public sealed class HouseMirrorTests : InputTestFixture
    {
        private const string Scene = "House";
        private const float Tolerance = 0.002f;
        private const string Entry = "house-entry";

        // Rule 3.2: the entry's east wall face.
        private const float EntryHalfX = 1.9812f;

        // Rule 3.14.4.
        private const float MirrorZ = -10.8204f;
        private const float Width = 2.4384f;
        private const float Bottom = 0.15f;
        private const float Top = 4.8768f;
        private const float FaceOffset = 0.04f;

        private PlayerTestSupport _player = new PlayerTestSupport();

        public override void Setup()
        {
            base.Setup();
            InputSystem.AddDevice<Keyboard>();
            InputSystem.AddDevice<Mouse>();
            _player = new PlayerTestSupport();
        }

        public override void TearDown()
        {
            PlayerTestSupport.RestoreTime();
            base.TearDown();
        }

        [UnityTest]
        public IEnumerator TheMirrorIsAnEntryMirror()
        {
            yield return _player.Load(Scene, false);
            var authoring = Mirror().GetComponent<DecorAuthoring>();
            Assert.IsNotNull(authoring, "EntryMirror has no DecorAuthoring");
            Assert.AreEqual(DecorKind.MIRROR, authoring.Kind, "kind");
            Assert.AreEqual(Entry, authoring.RoomId, "room");
        }

        [UnityTest]
        public IEnumerator TheMirrorFillsTheEntryEastWallFlushAndArchTopped()
        {
            yield return _player.Load(Scene, false);
            var bounds = Bounds(Mirror());
            Assert.AreEqual(EntryHalfX, bounds.max.x, Tolerance, $"the mirror's back is not on the entry's east wall: {bounds}");
            Assert.That(bounds.size.x, Is.LessThanOrEqualTo(0.06f), "the mirror stands too far off the wall");
            Assert.AreEqual(Width, bounds.size.z, Tolerance, "mirror width");
            Assert.AreEqual(MirrorZ, bounds.center.z, Tolerance, "mirror center z");
            Assert.AreEqual(Bottom, bounds.min.y, Tolerance, "mirror bottom");
            Assert.AreEqual(Top, bounds.max.y, Tolerance, "mirror top");
        }

        [UnityTest]
        public IEnumerator TheMirrorHoldsNoCollider()
        {
            yield return _player.Load(Scene, false);
            Assert.AreEqual(0, Mirror().GetComponentsInChildren<Collider>().Length, "EntryMirror holds a collider");

            // A ray east across the entry at mirror height stops short of the wall and must hit nothing.
            var from = new Vector3(1.0f, 2.0f, MirrorZ);
            var reach = EntryHalfX - from.x - 0.01f;
            Assert.IsFalse(Physics.Raycast(from, Vector3.right, out var hit, reach), $"the ray toward the mirror hit {(hit.collider != null ? hit.collider.name : string.Empty)}");
        }

        [UnityTest]
        public IEnumerator TheFaceIsTheMirrorArchMeshFacingWest()
        {
            yield return _player.Load(Scene, false);
            var filter = Mirror().GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.sharedMesh != null && f.sharedMesh.name == "MirrorArch");
            Assert.IsNotNull(filter, "EntryMirror has no MirrorArch face");
            var face = filter!;
            var renderer = face.GetComponent<MeshRenderer>();
            Assert.IsNotNull(renderer, "the face has no renderer");

            var bounds = renderer.bounds;
            Assert.AreEqual(EntryHalfX - FaceOffset, bounds.center.x, Tolerance, $"the face is not 0.04 m from the wall: {bounds}");
            Assert.AreEqual(Width, bounds.size.z, Tolerance, "face width");
            Assert.AreEqual(Bottom, bounds.min.y, Tolerance, "face bottom");
            Assert.AreEqual(Top, bounds.max.y, Tolerance, "face top");
            var archPoint = new Vector3(EntryHalfX - FaceOffset, 4.5f, MirrorZ);
            Assert.That(archPoint.y, Is.InRange(bounds.min.y, bounds.max.y), "the face does not reach into the arch");
            Assert.That(archPoint.z, Is.InRange(bounds.min.z, bounds.max.z), "the arch is off the mirror's center");

            var mesh = face.sharedMesh;
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            Assert.AreEqual(vertices.Length, normals.Length, "the face has no normals");
            foreach (var normal in normals)
            {
                var world = face.transform.TransformDirection(normal);
                Assert.That(Vector3.Dot(world, Vector3.left), Is.GreaterThan(0.999f), $"a face normal points {world}");
            }

            for (var i = 0; i < triangles.Length; i += 3)
            {
                var a = face.transform.TransformPoint(vertices[triangles[i]]);
                var b = face.transform.TransformPoint(vertices[triangles[i + 1]]);
                var c = face.transform.TransformPoint(vertices[triangles[i + 2]]);
                var front = Vector3.Cross(b - a, c - a);
                Assert.That(Vector3.Dot(front, Vector3.left), Is.GreaterThan(0f), $"triangle {i / 3} does not face west");
            }
        }

        private static GameObject Mirror()
        {
            var piece = GameObject.Find("/Decor/EntryMirror");
            Assert.IsNotNull(piece, "Decor/EntryMirror is missing");
            return piece;
        }

        /// <summary>The world bounds of every renderer under <paramref name="piece"/>.</summary>
        private static Bounds Bounds(GameObject piece)
        {
            var renderers = piece.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, $"{piece.name} has no renderer");
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers.Skip(1))
            {
                bounds.Encapsulate(renderer.bounds);
            }

            return bounds;
        }
    }
}
