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

        /// <summary>One spot as the builder writes it: where, how, which rooms, whether she blocks there, and how she moves.</summary>
        internal sealed class Spot
        {
            public Spot(string id, string room, Vector3 position, float yaw, GoldieSpotPose pose, bool start = false)
            {
                Id = id;
                Room = room;
                Position = position;
                Yaw = yaw;
                Pose = pose;
                Start = start;
            }

            public string Id { get; }

            public string Room { get; }

            public Vector3 Position { get; }

            public float Yaw { get; }

            public GoldieSpotPose Pose { get; }

            public bool Start { get; }

            public string[] AlsoIn { get; init; } = System.Array.Empty<string>();

            /// <summary>A box the player walks into while she is here, centered over her origin, or zero for none.</summary>
            public Vector3 Body { get; init; }

            /// <summary>True when the house dog's collider stands for her body here.</summary>
            public bool HouseDog { get; init; }

            public SpotMotion? Motion { get; init; }
        }

        /// <summary>The house's spots (docs/specs/20-goldie-story.md section 2).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly Spot[] HouseSpots =
        {
            // 1: her starting point, where the house dog stands facing the front door; the entry shows her here.
            new Spot("goldie-great-room", HouseBuilder.GreatRoom, new Vector3(0f, 0f, -5.6f), 180f, GoldieSpotPose.STAND, true) { AlsoIn = new[] { "house-entry" }, HouseDog = true },
            // 2: inside the wine cellar, the top of her skull on its south glass.
            new Spot("goldie-wine-cellar", HouseKitchen.Room, new Vector3(-13.4f, 0f, -3.49f), 180f, GoldieSpotPose.PRESS_GLASS),
            // 3: upside down outside the garage door's first glazed panel, the east-most.
            new Spot("goldie-garage", HouseGarage.Room, new Vector3(-34.55f, 3.38f, -9.98f), 0f, GoldieSpotPose.HANG_PEEK),
            // 4: over the border hedges at four places, one after each gate line crossed walking north.
            new Spot("goldie-garden", "house-garden", new Vector3(-47f, 0.95f, 2.75f), 0f, GoldieSpotPose.PEEK_OVER)
            {
                Motion = new SpotMotion
                {
                    SpotId = "goldie-garden",
                    Kind = SpotMotionKind.GATES,
                    Axis = 2,
                    Gates = new[] { 8f, 15f, 22f },
                    Anchors = new[] { new Vector3(-47f, 0.95f, 2.75f), new Vector3(-51f, 0.95f, 10f), new Vector3(-51f, 0.95f, 19f), new Vector3(-44f, 0.95f, 29.7f) },
                    Yaws = new[] { 0f, 90f, 90f, 180f },
                },
            },
            // 5: upside down outside the pool's first east window, on the building's inner side.
            new Spot("goldie-pool", "house-pool", new Vector3(-18.05f, 3.5f, 18f), 270f, GoldieSpotPose.HANG_PEEK),
            // 6: sprawled belly up on the girl's bed.
            new Spot("goldie-kid-girl", "house-kid-girl", new Vector3(27.2f, 0.58f, 14.7f), 0f, GoldieSpotPose.SPRAWL),
            // 7: bouncing on the boy's bed.
            new Spot("goldie-kid-boy", "house-kid-boy", new Vector3(25.3f, 0.58f, 8.6f), 90f, GoldieSpotPose.BOUNCE),
            // 8: walking backwards on the first treadmill, facing into the weight room.
            new Spot("goldie-gym", "house-gym", new Vector3(4.4f, 0.2f, 19.9f), 180f, GoldieSpotPose.MOONWALK),
            // 9: running outside the game room's north windows, level with the player.
            new Spot("goldie-game-room", "house-game-room", new Vector3(-10f, 0f, 14.6f), 180f, GoldieSpotPose.RUN_ALONG)
            {
                Motion = new SpotMotion
                {
                    SpotId = "goldie-game-room",
                    Kind = SpotMotionKind.TRACK,
                    Anchors = new[] { new Vector3(-18f, 0f, 14.6f), new Vector3(-2.6f, 0f, 14.6f) },
                },
            },
            // 10: waiting in the master closet beside the way in, seen from the bedroom through its opening.
            new Spot("goldie-master-closet", "house-master-closet", new Vector3(25.2f, 0f, -7.95f), 290f, GoldieSpotPose.STAND) { AlsoIn = new[] { "house-master-bedroom" }, Body = new Vector3(0.6f, 0.9f, 1.3f) },
            // 11: waiting by her own door at the east hall's end.
            new Spot("goldie-hall-east", "house-hall-east", new Vector3(33.6f, 0f, 3.6f), 270f, GoldieSpotPose.STAND) { Body = new Vector3(0.6f, 0.9f, 1.3f) },
            // 12: peeking around a corner at each other hall's far end (the turn into the next hall, or the door frame where the hall ends in a door); gone once the player comes up to it.
            Corner("goldie-hall-west", "house-hall-west", new Vector3(-21.9f, 0f, 4.2f), 180f, GoldieSpotPose.PEEK_LEFT),
            Corner("goldie-hall-pool", "house-hall-pool", new Vector3(-21.35f, 0f, 13.0f), 180f, GoldieSpotPose.PEEK_RIGHT),
            Corner("goldie-hall-kids", "house-hall-kids", new Vector3(19.85f, 0f, 11.3f), 180f, GoldieSpotPose.PEEK_LEFT),
            Corner("goldie-hall-north", "house-hall-north", new Vector3(8.75f, 0f, 12.9f), 90f, GoldieSpotPose.PEEK_RIGHT),
        };

        /// <summary>The playground's stand-ins (decision 8): standing in the south room, hanging from the north room's ceiling.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly Spot[] PlaygroundSpots =
        {
            new Spot("pg-goldie-main", PlaygroundBuilder.PlaygroundRoom, new Vector3(-11f, 0f, -6f), 45f, GoldieSpotPose.STAND, true),
            new Spot("pg-goldie-north", PlaygroundBuilder.NorthRoom, new Vector3(-6f, 3.95f, 22.5f), 180f, GoldieSpotPose.HANG_PEEK),
        };

        /// <summary>The outdoor rooms Goldie's story needs as boxes: id, lowest and highest corners.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        internal static readonly (string Room, Vector3 Min, Vector3 Max)[] HouseAreas =
        {
            ("house-garden", new Vector3(-51f, 0f, 2.7f), new Vector3(-35.2f, 4f, 29.7f)),
        };

        private static Spot Corner(string id, string room, Vector3 position, float yaw, GoldieSpotPose pose) =>
            new Spot(id, room, position, yaw, pose) { Motion = new SpotMotion { SpotId = id, Kind = SpotMotionKind.CORNER, VanishMeters = 3f } };

        /// <summary>Replaces the root in <paramref name="scene"/> with the spots of <paramref name="spots"/>.</summary>
        internal static void Build(Scene scene, Spot[] spots, (string Room, Vector3 Min, Vector3 Max)[]? areas = null)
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
                var go = new GameObject(spot.Id) { layer = PlaygroundBuilder.EnvironmentLayer };
                go.transform.SetParent(spotsRoot.transform, false);
                // The start spot follows the house dog, wherever the house places her (docs/specs/23-house-graybox.md rule 3.14.8).
                var place = spot.HouseDog && decorDog != null ? decorDog.transform.position : spot.Position;
                var yaw = spot.HouseDog && decorDog != null ? decorDog.transform.eulerAngles.y : spot.Yaw;
                go.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, yaw, 0f));
                Collider? body = spot.HouseDog ? blocker : null;
                if (spot.Body != Vector3.zero)
                {
                    var box = go.AddComponent<BoxCollider>();
                    box.center = Vector3.up * (spot.Body.y / 2f);
                    box.size = spot.Body;
                    box.enabled = false;
                    body = box;
                }

                go.AddComponent<GoldieSpotAuthoring>().Configure(spot.Id, spot.Room, spot.Pose, spot.Start, body, spot.AlsoIn);
            }

            foreach (var (room, min, max) in areas ?? System.Array.Empty<(string, Vector3, Vector3)>())
            {
                var area = new GameObject("Area-" + room);
                area.transform.SetParent(root.transform, false);
                area.AddComponent<GoldieRoomArea>().Configure(room, min, max);
            }

            var goldie = new GameObject("Goldie");
            goldie.transform.SetParent(root.transform, false);
            var view = goldie.AddComponent<GoldieStoryView>();
            var model = GoldieSkin.Dress(goldie.transform);
            view.Configure(model != null ? model.transform : null, stand, spots.Where(x => x.Motion != null).Select(x => x.Motion!).ToArray());
        }
    }
}
