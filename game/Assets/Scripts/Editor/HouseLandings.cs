using System.Linq;
using Golden.Runtime.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The root <c>RoomLandings</c>: one <see cref="RoomLanding"/> per house room, a step past the door a player first meets, facing into the room (docs/specs/30-room-hair.md rule 3.3).</summary>
    internal static class HouseLandings
    {
        /// <summary>The root's name.</summary>
        internal const string RootName = "RoomLandings";

        /// <summary>Rule 3.3.2's table: each room, the landing's floor point and its yaw in degrees.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Room, float X, float Z, float Yaw)[] Table =
        {
            ("house-great-room", 0f, -8.6f, 0f),
            ("house-kitchen", -11.7f, -5.5f, 270f),
            ("house-garage", -31.5f, -6.0f, 270f),
            ("house-garden", -39.0f, 3.5f, 0f),
            ("house-pool", -22.2f, 14.6f, 0f),
            ("house-game-room", -20.0f, 11.6f, 90f),
            ("house-gym", 9.75f, 14.4f, 0f),
            ("house-kid-girl", 17.5f, 14.4f, 0f),
            ("house-kid-boy", 26.0f, 5.2f, 0f),
            ("house-kids-bath", 34.3f, 11.5f, 90f),
            ("house-master-bedroom", 12.5f, -3.91f, 90f),
            ("house-master-bath", 24.0f, -2.6f, 90f),
            ("house-master-closet", 24.0f, -7.0f, 90f),
            ("house-hall-west", -12.8f, 2.57f, 270f),
            ("house-hall-pool", -22.2f, 4.6f, 0f),
            ("house-hall-east", 12.5f, 3.05f, 90f),
            ("house-hall-north", 12.0f, 12.1f, 90f),
            ("house-hall-kids", 21.55f, 5.0f, 0f),
        };

        /// <summary>Replaces the root <c>RoomLandings</c> in <paramref name="scene"/>.</summary>
        internal static void Build(Scene scene)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            foreach (var (room, x, z, yaw) in Table)
            {
                var landing = new GameObject(room);
                landing.transform.SetParent(root.transform, false);
                landing.transform.SetPositionAndRotation(new Vector3(x, 0f, z), Quaternion.Euler(0f, yaw, 0f));
                landing.AddComponent<RoomLanding>().Configure(room);
            }
        }
    }
}
