using System.IO;
using System.Linq;
using Golden.Runtime.Doors;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Goldie's room in the house (docs/specs/27-final-boss.md leg BOSS-6): the sign on <c>house-door-goldie</c>'s hall face, a root
    /// <c>Boss</c> holding the passage east of the door (inside x 35.3 to 39.3 and z 1.4 to 4.4, 3 m high, the portal in its last
    /// meter), the arena at (66, -200, 2.9) with its entrance on its west wall, and the boss components; writes <c>HouseBoss.asset</c>
    /// and assigns it to the house level, with the room <c>goldies-room</c>. Runs after <c>HouseDoors</c>, the HUD, the player and the
    /// developer tools.
    /// </summary>
    internal static class HouseGoldie
    {
        /// <summary>Goldie's door in the house.</summary>
        internal const string DoorId = "house-door-goldie";

        /// <summary>The door's center, in the east hall's east wall.</summary>
        internal static Vector3 DoorCenter => new Vector3(35.2f, 0f, 2.9f);

        private const string BossConfigPath = "Assets/Config/Levels/HouseBoss.asset";
        private const float PassageWest = 35.3f;
        private const float PassageEast = 39.3f;
        private const float PassageSouth = 1.4f;
        private const float PassageNorth = 4.4f;
        private const float PassageHeight = 3f;
        private const float Slab = 0.5f;

        private static Vector3 PassagePortal => new Vector3(38.8f, 0f, 2.9f);

        private static Vector3 ArenaCenter => new Vector3(66f, -200f, 2.9f);

        /// <summary>In the east hall, 1 m west of the door, facing it.</summary>
        private static Vector3 KickOutPoint => new Vector3(34.2f, 0f, 2.9f);

        private const float KickOutYawDegrees = 90f;

        /// <summary>The last shot looks north from the living room over the couches to the fireplace, with Goldie asleep on the hearth.</summary>
        private static Vector3 FinalShotPosition => new Vector3(0f, 2.2f, -3.5f);

        private static Vector3 FinalBedPoint => new Vector3(0f, 0f, 3.6f);

        /// <summary>Builds Goldie's room into <paramref name="scene"/>; throws when the door or the house level is missing.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == PlaygroundBuilder.BossName))
            {
                Object.DestroyImmediate(old);
            }

            var doors = scene.GetRootGameObjects().FirstOrDefault(go => go.name == "Doors");
            var door = doors != null ? doors.transform.Find(DoorId) : null;
            var station = door != null ? door.GetComponent<DoorStation>() : null;
            if (door == null || station == null)
            {
                throw new System.InvalidOperationException($"{DoorId} is missing; build the house doors first.");
            }

            // The sign hangs on the hall face, toward -x, where the player reads it (rule 3.1.5).
            var sign = BossArenaBuilder.BuildSign(door, station, DoorId, Vector3.left, 0f);
            sign.transform.position = door.position + (Vector3.left * 0.3f);

            var boss = new GameObject(PlaygroundBuilder.BossName);
            SceneManager.MoveGameObjectToScene(boss, scene);
            BuildPassage(boss.transform);
            var arena = BossArenaBuilder.Build(scene, boss.transform, PassagePortal, ArenaCenter);
            BossArenaBuilder.BuildSystems(scene, boss.transform, arena);

            var level = AssetDatabase.LoadAssetAtPath<Golden.Config.LevelConfig>(HouseBuilder.LevelPath);
            if (level == null)
            {
                throw new FileNotFoundException($"{HouseBuilder.LevelPath} is missing", HouseBuilder.LevelPath);
            }

            BossArenaBuilder.WriteBossConfig(BossConfigPath, level, DoorId, arena, KickOutPoint, KickOutYawDegrees, FinalShotPosition, FinalBedPoint);
        }

        /// <summary>The passage east of the door: a floor, a ceiling, two side walls, a dark end wall and a small warm light.</summary>
        private static void BuildPassage(Transform boss)
        {
            var wall = PlaygroundBuilder.LitMaterial("Wall", PlaygroundBuilder.Hex(0xB5B5B5));
            var dark = PlaygroundBuilder.LitMaterial("Letter", PlaygroundBuilder.Hex(0x303030));
            var passage = new GameObject("Passage") { layer = PlaygroundBuilder.EnvironmentLayer };
            passage.transform.SetParent(boss, false);
            var midX = (PassageWest + PassageEast) / 2f;
            var midZ = (PassageSouth + PassageNorth) / 2f;
            var length = PassageEast - PassageWest;
            var width = PassageNorth - PassageSouth;
            PlaygroundBuilder.Box(passage.transform, "PassageFloor", new Vector3(midX, -Slab / 2f, midZ), new Vector3(length, Slab, width + (2f * Slab)), wall);
            PlaygroundBuilder.Box(passage.transform, "PassageCeiling", new Vector3(midX, PassageHeight + (Slab / 2f), midZ), new Vector3(length, Slab, width + (2f * Slab)), wall);
            PlaygroundBuilder.Box(passage.transform, "PassageWallSouth", new Vector3(midX, PassageHeight / 2f, PassageSouth - (Slab / 2f)), new Vector3(length, PassageHeight, Slab), wall);
            PlaygroundBuilder.Box(passage.transform, "PassageWallNorth", new Vector3(midX, PassageHeight / 2f, PassageNorth + (Slab / 2f)), new Vector3(length, PassageHeight, Slab), wall);
            PlaygroundBuilder.Box(passage.transform, "PassageEnd", new Vector3(PassageEast + (Slab / 2f), PassageHeight / 2f, midZ), new Vector3(Slab, PassageHeight, width + (2f * Slab)), dark);
            foreach (var renderer in passage.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }

            var lamp = PlaygroundBuilder.Fixture(passage.transform, "PassageLight", new Vector3(midX - 0.5f, PassageHeight - 0.4f, midZ));
            PlaygroundBuilder.AddLight(lamp, Vector3.zero, LightType.Point, 5f, 1.5f, LightShadows.None);
        }
    }
}
