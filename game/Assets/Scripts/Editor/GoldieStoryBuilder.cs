using System.Linq;
using Golden.Core.Goldie;
using Golden.Presentation.Goldie;
using Golden.Runtime.Goldie;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>
    /// Builds the root <see cref="RootName"/> (docs/specs/20-goldie-story.md): Goldie's spots as <c>GoldieSpotAuthoring</c>, the
    /// <c>GoldieStoryDriver</c> that tells the story where the player stands, and the dressed Goldie of <c>GoldieStoryView</c>.
    /// </summary>
    internal static class GoldieStoryBuilder
    {
        public const string RootName = "GoldieStory";

        /// <summary>The house's spots: id, room, position, yaw, pose, start.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Id, string Room, Vector3 Position, float Yaw, GoldieSpotPose Pose, bool Start)[] HouseSpots =
        {
            // Spot 1: her starting point past the entry on the left, where the house dog stood (rule 3.14.8).
            ("goldie-great-room", HouseBuilder.GreatRoom, new Vector3(-3.6f, 0f, -7.6f), 135f, GoldieSpotPose.STAND, true),
            // Spot 2: inside the wine cellar, up against its south glass, facing out into the kitchen.
            ("goldie-wine-cellar", HouseKitchen.Room, new Vector3(-13.4f, 0f, -3.49f), 180f, GoldieSpotPose.PRESS_GLASS, false),
            // Spot 3: outside the garage door's glazed top row, at its first panel, the east-most, nearest the kitchen door: hanging upside
            // down from above, peering in and down at the player.
            ("goldie-garage", HouseGarage.Room, new Vector3(-34.55f, 3.38f, -9.98f), 0f, GoldieSpotPose.HANG_PEEK, false),
        };

        /// <summary>The playground's stand-ins (rule 4.8): standing in the south room, hanging from the north room's ceiling.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Id, string Room, Vector3 Position, float Yaw, GoldieSpotPose Pose, bool Start)[] PlaygroundSpots =
        {
            ("pg-goldie-main", PlaygroundBuilder.PlaygroundRoom, new Vector3(-11f, 0f, -6f), 45f, GoldieSpotPose.STAND, true),
            ("pg-goldie-north", PlaygroundBuilder.NorthRoom, new Vector3(-6f, 3.95f, 22.5f), 180f, GoldieSpotPose.HANG_PEEK, false),
        };

        /// <summary>Replaces the root in <paramref name="scene"/> with the spots of <paramref name="spots"/>.</summary>
        internal static void Build(Scene scene, (string Id, string Room, Vector3 Position, float Yaw, GoldieSpotPose Pose, bool Start)[] spots)
        {
            foreach (var old in scene.GetRootGameObjects().Where(go => go.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
            var roots = scene.GetRootGameObjects();
            var player = roots.FirstOrDefault(go => go.name == "Player");
            root.AddComponent<GoldieStoryDriver>().Configure(player != null ? player.transform : null);

            // The house dog: its collider stands for her only while she is at her start, and its static skin gives way to her.
            var decorDog = GameObject.Find("/Decor/Dog");
            var blocker = decorDog != null ? decorDog.GetComponent<BoxCollider>() : null;
            var houseDog = roots.SelectMany(go => go.GetComponentsInChildren<Golden.Presentation.Characters.DogIdle>(true)).FirstOrDefault();
            var stand = houseDog != null ? houseDog.GetComponentsInChildren<Renderer>(true) : System.Array.Empty<Renderer>();

            var spotsRoot = new GameObject("Spots");
            spotsRoot.transform.SetParent(root.transform, false);
            foreach (var spot in spots)
            {
                var go = new GameObject(spot.Id);
                go.transform.SetParent(spotsRoot.transform, false);
                go.transform.SetPositionAndRotation(spot.Position, Quaternion.Euler(0f, spot.Yaw, 0f));
                go.AddComponent<GoldieSpotAuthoring>().Configure(spot.Id, spot.Room, spot.Pose, spot.Start, spot.Start ? blocker : null);
            }

            var goldie = new GameObject("Goldie");
            goldie.transform.SetParent(root.transform, false);
            var view = goldie.AddComponent<GoldieStoryView>();
            var model = GoldieSkin.Dress(goldie.transform);
            view.Configure(model != null ? model.transform : null, stand);
        }
    }
}
