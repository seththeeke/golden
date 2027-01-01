using System.Collections;
using System.Linq;
using Golden.Core.Ids;
using Golden.Presentation.Equipment;
using Golden.Runtime.Tests.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Golden.Runtime.Tests.Equipment
{
    /// <summary>docs/specs/27-tool-art.md section 8: every utensil draws its Blender model.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ToolModelTests : InputTestFixture
    {
        private PlayerTestSupport _player = new PlayerTestSupport();

        /// <summary>Each modeled tool, the path of its model under <c>Model</c>, and a part only its Blender model has; a tool joins in the leg that models it.</summary>
        private static readonly (string Id, string Root, string ModelPart)[] Modeled =
        {
            ("lint-roller", "LintRoller", "Handle"),
            ("mjolnir", "Mjolnir", "Head/Runes"),
            ("broom", "Broom", "BroomPivot/Head/Bristles/Tuft6"),
            ("hand-vacuum", "HandVacuum", "Body/DustCup"),
            ("shop-vacuum", "ShopVacuum", "Wand/NozzleHead/Brush"),
            ("experiment-g1", "ExperimentG1", "Pivot/Gauge/Needle"),
            ("furiminator", "Furiminator", "Pivot/FinRing"),
            ("particle-obliterator", "ParticleObliterator", "Pivot/VentsLeft"),
            ("pocket-black-holes", "PocketBlackHoles", "InnerRing"),
        };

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
        public IEnumerator EveryModeledToolShowsItsBlenderModelAndNoPrimitives()
        {
            yield return _player.Load();
            var view = Object.FindAnyObjectByType<HeldToolView>();
            foreach (var (id, rootName, modelPart) in Modeled)
            {
                _player.Session.Loadout.Grant(new EquipmentId(id));
                _player.Session.Loadout.Equip(new EquipmentId(id));
                yield return null;
                var root = view.transform.Find("Model/" + rootName);
                Assert.IsNotNull(root, $"{id}: no Model/{rootName}");
                Assert.IsTrue(root.gameObject.activeInHierarchy, $"{id}: its model is hidden");
                Assert.IsNotNull(root.Find(modelPart), $"{id}: no {modelPart}, so the Blender model is not drawn");
                var primitives = root.GetComponentsInChildren<MeshFilter>(true).Where(f => f.sharedMesh != null && (f.sharedMesh.name == "Cube" || f.sharedMesh.name == "Cylinder" || f.sharedMesh.name == "Sphere")).Select(f => f.name).ToList();
                Assert.IsEmpty(primitives, $"{id} still draws primitives: {string.Join(", ", primitives)}");
                Assert.IsNotNull(view.ModelTip, $"{id} has no tip");
                Assert.IsTrue(view.ModelTip!.IsChildOf(root), $"{id}: the tip is not on its model");
            }
        }

        /// <summary>Each held tool's grip hand and the grip point it rides (docs/specs/27-tool-art.md rule 3.3).</summary>
        private static readonly (string Id, string Hand, bool Left)[] Held =
        {
            ("broom", "RightWand", true),
            ("hand-vacuum", "RightPistol", false),
            ("shop-vacuum", "RightWand", true),
            ("particle-obliterator", "RightPistol", true),
            ("pocket-black-holes", "RightOpen", false),
        };

        [UnityTest]
        public IEnumerator EachToolIsHeldByItsGripHandRidingItsGripPoint()
        {
            yield return _player.Load();
            var view = Object.FindAnyObjectByType<HeldToolView>();
            foreach (var (id, hand, left) in Held)
            {
                _player.Session.Loadout.Grant(new EquipmentId(id));
                _player.Session.Loadout.Equip(new EquipmentId(id));
                yield return null;
                var rig = view.ShownRig;
                Assert.IsNotNull(rig, id);
                Assert.IsNotNull(rig!.GripRight, $"{id} has no right grip point");
                var held = rig.GripRight!.Find(hand);
                Assert.IsNotNull(held, $"{id}: {hand} is not on its grip point");
                Assert.IsTrue(held.gameObject.activeInHierarchy, $"{id}: {hand} is hidden");
                Assert.IsFalse(view.transform.Find("Hands/RightHand").gameObject.activeSelf, $"{id}: the tweezers hand still shows");
                Assert.AreEqual(left, rig.GripLeft != null && rig.GripLeft.childCount > 0, $"{id}: the left hand's grip");
            }

            _player.Session.Loadout.Grant(new EquipmentId("tweezers"));
            _player.Session.Loadout.Equip(new EquipmentId("tweezers"));
            yield return null;
            Assert.IsTrue(view.transform.Find("Hands/RightHand").gameObject.activeSelf, "the tweezers hand did not come back");
        }
    }
}
