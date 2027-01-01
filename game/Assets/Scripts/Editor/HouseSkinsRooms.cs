using System.Collections.Generic;
using System.IO;
using System.Linq;
using Golden.Presentation.Skins;
using Golden.Runtime.Interaction;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The whole house past the Great Room: every room's surfaces and its kit models (docs/specs/26-house-art.md sections 3.3 and 4.12).</summary>
    public static partial class HouseSkins
    {
        public const string KitMaterialsFolder = "Assets/Art/Materials/House/Kit";
        private const string PlaceholderFolder = "Assets/Art/Placeholder";

        /// <summary>The floor surface of every room the Great Room's oak does not cover (rule 3.3.1).</summary>
        public static readonly Dictionary<string, string> RoomFloors = new Dictionary<string, string>
        {
            { "Kitchen", "FloorTile" },
            { "MasterBath", "BathTile" },
            { "KidsBath", "BathTile" },
            { "MasterBedroom", "BedroomCarpet" },
            { "KidBoy", "BedroomCarpet" },
            { "KidGirl", "BedroomCarpet" },
            { "Pool", "PoolDeck" },
            { "Garage", "Concrete" },
        };

        /// <summary>Real-world size in meters of one repeat of each whole-house texture (art-source/housesurfaces/build.py); art-source/roomkits/kitstyle.py holds the same sizes for model UVs.</summary>
        private static readonly Dictionary<string, float> KitMeters = new Dictionary<string, float>
        {
            { "FloorTile", 1.2f },
            { "BathTile", 1.2f },
            { "BedroomCarpet", 1.0f },
            { "PoolDeck", 3.0f },
            { "Concrete", 2.4f },
            { "Gravel", 1.0f },
        };

        /// <summary>The look of each kit material, by the graybox material its parts carried: texture, color (-1 keeps the graybox color), smoothness, metallic.</summary>
        private static readonly Dictionary<string, (string? Texture, int Rgb, float Smoothness, float Metallic)> KitLooks = new Dictionary<string, (string?, int, float, float)>
        {
            { "Wood", ("WoodGrain", 0xC8A57A, 0.38f, 0f) },
            { "DarkWood", ("WoodGrain", 0x6B4A33, 0.42f, 0f) },
            { "Door", ("WoodGrain", 0xB98A5A, 0.45f, 0f) },
            { "Frame", (null, 0xF4F2EC, 0.55f, 0f) },
            { "Fabric", ("FabricWeave", -1, 0.05f, 0f) },
            { "CurtainFabric", ("FabricWeave", -1, 0.05f, 0f) },
            { "ClosetFabricCharcoal", ("FabricWeave", -1, 0.05f, 0f) },
            { "ClosetFabricCream", ("FabricWeave", -1, 0.05f, 0f) },
            { "ClosetFabricNavy", ("FabricWeave", -1, 0.05f, 0f) },
            { "ClosetFabricOlive", ("FabricWeave", -1, 0.05f, 0f) },
            { "ClosetFabricRust", ("FabricWeave", -1, 0.05f, 0f) },
            { "Carpet", ("BedroomCarpet", -1, 0.03f, 0f) },
            { "GameRug", ("BedroomCarpet", -1, 0.03f, 0f) },
            { "HallRunner", ("BedroomCarpet", -1, 0.03f, 0f) },
            { "Roller", ("FabricWeave", -1, 0.05f, 0f) },
            { "GameFelt", ("FabricWeave", -1, 0.08f, 0f) },
            { "Leather", ("Leather", -1, 0.38f, 0f) },
            { "Steel", ("BrushedMetal", -1, 0.72f, 0.9f) },
            { "Bronze", ("BrushedMetal", -1, 0.62f, 0.9f) },
            { "CabinetMetal", ("BrushedMetal", -1, 0.5f, 0.6f) },
            { "Stone", ("Marble", 0xF2F0EC, 0.62f, 0f) },
            { "StoneLight", ("PoolDeck", 0xE4DED2, 0.18f, 0f) },
            { "Tile", ("WhiteTile", 0xFFFFFF, 0.75f, 0f) },
            { "PoolTile", ("WhiteTile", 0x9FD6DE, 0.8f, 0f) },
            { "Concrete", ("Concrete", 0xFFFFFF, 0.15f, 0f) },
            { "Soot", (null, 0x232326, 0.35f, 0f) },
            { "Foliage", ("Leather", 0x4F7F3A, 0.2f, 0f) },
            { "Hedge", ("Leather", 0x3B6A30, 0.15f, 0f) },
            { "CarPaint", (null, -1, 0.72f, 0.3f) },
            { "CarGlass", (null, 0x1C232B, 0.95f, 0.3f) },
            { "BikeFrame", (null, -1, 0.8f, 0.4f) },
            { "StorageBin", (null, -1, 0.45f, 0f) },
            { "PoolSlide", (null, -1, 0.85f, 0f) },
            { "LampShade", ("FabricWeave", -1, 0.05f, 0f) },
            { "Canvas", ("FabricWeave", -1, 0.05f, 0f) },
        };

        /// <summary>How fast the fountain's water flows, in UV repeats per second (rule 4.13.3).</summary>
        public const float FountainFlowSpeed = 1.2f;

        /// <summary>Graybox materials whose kit copy glows: the screens, neon and tail lights.</summary>
        private static readonly string[] KitGlows = { "GameScreen", "GameNeon", "TailLight", "HouseEmissive" };

        private static void BuildRoomSurfaces(Scene scene, Transform parent)
        {
            var plaster = LitMaterial("Plaster", 0xFFFFFF, 0.12f, 0f, "Plaster", 0.35f);
            var ceiling = LitMaterial("Ceiling", 0xFFFFFF, 0.08f, 0f, "Ceiling", 0.5f);
            var oak = LitMaterial("OakFloor", 0xFFFFFF, 0.42f, 0f, "OakFloor", 0.6f);
            var floors = new Dictionary<string, Material>
            {
                { "FloorTile", LitMaterial("FloorTile", 0xFFFFFF, 0.55f, 0f, "FloorTile", 0.6f) },
                { "BathTile", LitMaterial("BathTile", 0xFFFFFF, 0.7f, 0f, "BathTile", 0.6f) },
                { "BedroomCarpet", LitMaterial("BedroomCarpet", 0xFFFFFF, 0.03f, 0f, "BedroomCarpet", 0.8f) },
                { "PoolDeck", LitMaterial("PoolDeck", 0xFFFFFF, 0.2f, 0f, "PoolDeck", 0.5f) },
                { "Concrete", LitMaterial("Concrete", 0xFFFFFF, 0.2f, 0f, "Concrete", 0.5f) },
            };
            foreach (Transform room in Require(scene, "House").transform)
            {
                if (room.name == "GreatRoom" || room.name == "Entry")
                {
                    continue;
                }

                foreach (Transform child in room)
                {
                    var renderer = child.GetComponent<Renderer>();
                    if (renderer == null || !HouseRoomKits.IsSurface(child.name))
                    {
                        continue;
                    }

                    if (child.name == "Floor")
                    {
                        var floor = RoomFloors.TryGetValue(room.name, out var name) ? name : "OakFloor";
                        SurfaceCopy(parent, renderer, floor == "OakFloor" ? oak : floors[floor], floor == "OakFloor" ? SurfaceMeters["OakFloor"] : KitMeters[floor]).name = room.name + "Floor";
                    }
                    else if (child.name == "Ceiling")
                    {
                        SurfaceCopy(parent, renderer, ceiling, SurfaceMeters["Ceiling"]).name = room.name + "Ceiling";
                    }
                    else
                    {
                        SurfaceCopy(parent, renderer, plaster, SurfaceMeters["Plaster"]).name = room.name + child.name;
                    }
                }
            }
        }

        /// <summary>Draws every piece of every drawn kit with its type's model (section 4.12).</summary>
        private static void BuildRooms(Scene scene, Transform root)
        {
            var group = Group(root, HouseRoomKits.SkinGroup);
            var paintings = KitPaintings();
            var skinned = HouseRoomKits.SkinnedOutsideKits(scene);
            foreach (var kitName in HouseRoomKits.Drawn)
            {
                var kit = HouseRoomKits.Load(kitName);
                ConfigureKitModels(kitName, kit);
                var parent = Group(group, kitName);
                var types = kit.types.ToDictionary(t => t.name);
                foreach (var piece in kit.pieces)
                {
                    var go = HouseRoomKits.FindPiece(scene, piece.path) ?? throw new System.InvalidOperationException($"The house has no {piece.path}; re-export the room kit {kitName}");
                    var parts = HouseRoomKits.PartsOf(go, skinned, kitName == "Garden");
                    var expected = types[piece.type].parts.Max(p => p.r) + 1;
                    if (parts.Count != expected)
                    {
                        throw new System.InvalidOperationException($"{piece.path} has {parts.Count} parts, its kit type {piece.type} {expected}; re-export the room kit {kitName}");
                    }

                    var skin = SkinAt(parent, go.name, go.transform, parts.ToArray());
                    var model = AddModel(skin, HouseRoomKits.ModelPath(kitName, piece.type), Vector3.zero, Quaternion.identity, Vector3.one);
                    HangPainting(model, paintings, piece.path);
                    if (go.GetComponent<Golden.Presentation.Doors.DoorView>() != null)
                    {
                        skin.GetComponent<ModelSkin>().ConfigureFollow(go.transform);
                        HighlightSkin(go, skin);
                    }
                }
            }

            ConfigureKitMaterials();
            if (HouseRoomKits.Drawn.Contains("Garden"))
            {
                BuildGardenGround(scene, Group(group, "GardenGround"));
            }
        }

        /// <summary>The plaza around the fountain (rule 4.13.2): a lawn parterre with a gravel square around the fountain and a gravel walk through it north to south.</summary>
        private static readonly (Vector3 Center, Vector3 Size, string Surface)[] GardenPlaza =
        {
            (new Vector3(-43.1f, 0.003f, 16.2f), new Vector3(6.4f, 0.006f, 8.4f), "Lawn"),
            (new Vector3(-43.1f, 0.006f, 16.2f), new Vector3(5.0f, 0.006f, 5.0f), "Gravel"),
            (new Vector3(-43.1f, 0.006f, 16.2f), new Vector3(1.8f, 0.006f, 8.4f), "Gravel"),
        };

        /// <summary>The garden's ground: gravel walks over the whole maze, and the plaza's lawn parterre (rule 4.13.2).</summary>
        private static void BuildGardenGround(Scene scene, Transform parent)
        {
            var gravel = LitMaterial("Gravel", 0xFFFFFF, 0.12f, 0f, "Gravel", 0.8f);
            var lawn = LitMaterial("Lawn", 0xFFFFFF, 0.05f, 0f, "Lawn", 0.5f);
            var ground = Require(scene, "Garden/" + HouseRoomKits.GardenGround).GetComponent<Renderer>();
            SurfaceCopy(parent, ground, gravel, KitMeters["Gravel"]).name = "GardenGravel";
            for (var i = 0; i < GardenPlaza.Length; i++)
            {
                var (center, size, surface) = GardenPlaza[i];
                SurfaceBox(parent, $"Plaza{surface}{i}", center, size, surface == "Lawn" ? lawn : gravel, surface == "Lawn" ? SurfaceMeters["Lawn"] : KitMeters["Gravel"]);
            }
        }

        /// <summary>The painting count of art-source/roomkits/art.py.</summary>
        private const int KitPaintingCount = 12;

        /// <summary>The kit painting materials <c>KitArt0</c> to <c>KitArt11</c>, created when missing.</summary>
        private static Material[] KitPaintings()
        {
            Directory.CreateDirectory(KitMaterialsFolder);
            var paintings = new Material[KitPaintingCount];
            for (var n = 0; n < KitPaintingCount; n++)
            {
                var path = $"{KitMaterialsFolder}/KitArt{n}.mat";
                paintings[n] = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (paintings[n] == null)
                {
                    paintings[n] = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = $"KitArt{n}" };
                    AssetDatabase.CreateAsset(paintings[n], path);
                }
            }

            return paintings;
        }

        /// <summary>Gives each canvas of <paramref name="model"/> the painting its piece path picks, so pictures of one type differ from piece to piece.</summary>
        private static void HangPainting(GameObject model, Material[] paintings, string piecePath)
        {
            var hash = 2166136261u;
            foreach (var c in piecePath)
            {
                hash = (hash ^ c) * 16777619u;
            }

            foreach (var renderer in model.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                var changed = false;
                for (var i = 0; i < materials.Length; i++)
                {
                    if (materials[i] != null && materials[i].name.StartsWith("KitArt", System.StringComparison.Ordinal))
                    {
                        materials[i] = paintings[(int)(hash % KitPaintingCount)];
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }
        }

        /// <summary>Adds the skin's renderers to the door's highlight, so aiming at a door lightens the model the player sees.</summary>
        private static void HighlightSkin(GameObject piece, GameObject skin)
        {
            var highlight = piece.GetComponentInParent<InteractableHighlight>();
            if (highlight == null)
            {
                return;
            }

            var serialized = new SerializedObject(highlight);
            var list = serialized.FindProperty("renderers");
            foreach (var renderer in skin.GetComponentsInChildren<Renderer>(true))
            {
                list.InsertArrayElementAtIndex(list.arraySize);
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = renderer;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Configures the import of each kit model that has not been configured yet, remapping its materials to the shared kit materials.</summary>
        private static void ConfigureKitModels(string kitName, HouseRoomKits.Kit kit)
        {
            Directory.CreateDirectory(KitMaterialsFolder);
            foreach (var type in kit.types)
            {
                var path = HouseRoomKits.ModelPath(kitName, type.name);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    throw new FileNotFoundException($"Build the room kit {kitName} first (art-source/roomkits/build.py)", path);
                }

                if (importer.GetExternalObjectMap().Count == 0)
                {
                    ArtModelImport.Configure(path);
                }
            }
        }

        /// <summary>Sets every kit material to its look: the graybox material's color and settings, with the texture, color and finish of <see cref="KitLooks"/>.</summary>
        private static void ConfigureKitMaterials()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { KitMaterialsFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                var name = material.name;
                if (name.StartsWith("KitArt", System.StringComparison.Ordinal))
                {
                    material.shader = Shader.Find("Universal Render Pipeline/Lit");
                    material.SetTexture("_BaseMap", Texture($"Art_{name}_Albedo"));
                    material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_Smoothness", 0.12f);
                    material.SetFloat("_Metallic", 0f);
                    EditorUtility.SetDirty(material);
                    continue;
                }

                if (name == "FountainWater")
                {
                    material.shader = Shader.Find("Golden/FlowingWater");
                    material.SetColor("_BaseColor", new Color(0.55f, 0.78f, 0.82f, 0.6f));
                    material.SetColor("_FoamColor", new Color(0.95f, 0.98f, 1f, 0.9f));
                    material.SetFloat("_FlowSpeed", FountainFlowSpeed);
                    material.SetFloat("_RippleScale", 6f);
                    material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                    EditorUtility.SetDirty(material);
                    continue;
                }

                if (name == "HedgeBody" || name == "HedgeLeaves")
                {
                    Fur(path, name == "HedgeBody" ? 0x1E3218 : 0x4F8040, name == "HedgeBody" ? null : "LeafCard_Albedo", name == "HedgeBody" ? 0.2f : 1.0f, 0xB6D877, name == "HedgeBody" ? 0x1E3318 : 0x26401F);
                    continue;
                }

                var source = AssetDatabase.LoadAssetAtPath<Material>($"{PlaceholderFolder}/{(name == "PoolTile" ? "Tile" : name == "CarGlass" ? "Soot" : name)}.mat");

                if (source != null)
                {
                    material.CopyPropertiesFromMaterial(source);
                    material.shader = source.shader;
                }

                if (KitLooks.TryGetValue(name, out var look))
                {
                    if (look.Rgb >= 0)
                    {
                        material.SetColor("_BaseColor", PlaygroundBuilder.Hex(look.Rgb));
                    }

                    material.SetFloat("_Smoothness", look.Smoothness);
                    material.SetFloat("_Metallic", look.Metallic);
                    material.SetTexture("_BaseMap", look.Texture == null ? null : Texture(look.Texture + "_Albedo"));
                    var normal = look.Texture == null ? null : Texture(look.Texture + "_Normal");
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", 0.6f);
                    if (normal != null)
                    {
                        material.EnableKeyword("_NORMALMAP");
                    }
                    else
                    {
                        material.DisableKeyword("_NORMALMAP");
                    }
                }
                else if (name.StartsWith("Bottle", System.StringComparison.Ordinal))
                {
                    material.SetFloat("_Smoothness", 0.88f);
                }

                if (KitGlows.Contains(name))
                {
                    var color = material.GetColor("_BaseColor");
                    material.SetColor("_EmissionColor", color * (name == "HouseEmissive" ? 1.4f : 1.1f));
                    material.EnableKeyword("_EMISSION");
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
                }

                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
            }
        }
    }
}
