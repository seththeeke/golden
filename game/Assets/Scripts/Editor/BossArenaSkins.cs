using System.Collections.Generic;
using System.Linq;
using Golden.Presentation.Boss;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// Skins Goldie's barn (docs/specs/31-goldie-art.md section 3.1) over the arena that <see cref="BossArenaBuilder"/> builds:
    /// the Blender wall bays, gables, roof and trusses of art-source/barn/build.py tiled around the arena, the gray-box walls, gables,
    /// roof, rafters and flap left as colliders with no renderers; a straw floor; hay, lanterns, bowls and toys along the walls; and a
    /// shaft of sunlight through each gable window. Both arenas share it, whichever walls hold the entrance and the dog flap.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    internal static class BossArenaSkins
    {
        public const string SkinsName = "BarnSkins";

        /// <summary>The wall bays per wall: 50 m in 5.556 m bays, the middle one holding the entrance or the flap.</summary>
        public const int Bays = 9;

        private const string ModelsFolder = "Assets/Art/Models";
        private const string MaterialsFolder = "Assets/Art/Materials/Barn";
        private const float WoodMeters = 2f;
        private const float StrawMeters = 2f;
        private const int StrawPatches = 44;
        private const int Seed = 29;

        /// <summary>Every model art-source/barn/build.py writes.</summary>
        internal static readonly string[] Models =
        {
            "BarnWall", "BarnWallDoorway", "BarnWallFlap", "BarnGable", "BarnRoof", "BarnTruss", "BarnPost",
            "HayBale", "HayStack", "RoundBale", "StrawTufts", "BarnLantern", "FeedBowl", "WaterBowl",
            "GiantTennisBall", "RopeToy", "ChewBone", "DogBed",
        };

        /// <summary>The fleece's shell layers on the bed's lining.</summary>
        public const int FleeceLayerCount = 8;

        /// <summary>Props along the walls, in arena coordinates: model, x, z, yaw, and whether the player collides with it.</summary>
        private static readonly (string Model, float X, float Z, float Yaw, bool Solid)[] Props =
        {
            ("HayStack", -21.3f, -21.3f, 30f, true),
            ("HayStack", 21.3f, 21.3f, 210f, true),
            ("HayStack", 21.5f, -21.2f, 135f, true),
            ("HayStack", -21.5f, 21.0f, -45f, true),
            ("RoundBale", -23.1f, 9.5f, 90f, true),
            ("RoundBale", -23.1f, 11.4f, 90f, true),
            ("RoundBale", 23.1f, -10.5f, 90f, true),
            ("HayBale", -17.6f, -23.6f, 8f, true),
            ("HayBale", -16.4f, -23.5f, -4f, true),
            ("HayBale", 16.0f, 23.5f, 84f, true),
            ("FeedBowl", -11.5f, -22.9f, 0f, true),
            ("WaterBowl", -8.8f, -22.9f, 0f, true),
            ("GiantTennisBall", 18.5f, -19.8f, 0f, true),
            ("GiantTennisBall", -19.4f, 17.2f, 40f, true),
            ("RopeToy", 10.5f, 21.8f, 20f, false),
            ("ChewBone", -13.5f, 21.2f, -30f, false),
        };

        /// <summary>Skins the arena under <paramref name="arena"/>, whose entrance lies on the wall opposite <paramref name="inward"/>.</summary>
        internal static void Apply(Transform arena, Vector3 inward)
        {
            var old = arena.Find(SkinsName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            ConfigureMaterials();
            HidePlaceholders(arena);
            var skins = new GameObject(SkinsName) { layer = PlaygroundBuilder.EnvironmentLayer };
            skins.transform.SetParent(arena, false);
            var entranceSide = -inward;

            foreach (var side in new[] { Vector3.forward, Vector3.back, Vector3.right, Vector3.left })
            {
                var along = Vector3.Cross(Vector3.up, side);
                var face = Quaternion.LookRotation(-side, Vector3.up);
                for (var i = 0; i < Bays; i++)
                {
                    var offset = -BossArenaBuilder.HalfWidth + (BossArenaBuilder.HalfWidth * 2f / Bays * (i + 0.5f));
                    var model = i != Bays / 2 ? "BarnWall" : side == entranceSide ? "BarnWallDoorway" : side == inward ? "BarnWallFlap" : "BarnWall";
                    var bay = Place(skins.transform, model, (side * BossArenaBuilder.HalfWidth) + (along * offset), face);
                    if (model == "BarnWallFlap")
                    {
                        var flap = bay.transform.Find("Flap");
                        if (flap != null)
                        {
                            bay.AddComponent<DogFlapSwing>().Configure(flap);
                        }
                    }

                    // A lantern on every other post, clear of the entrance and the flap.
                    if (i % 2 == 1 && i != Bays / 2 && i != (Bays / 2) + 1)
                    {
                        var postOffset = offset - (BossArenaBuilder.HalfWidth / Bays) + 0.15f;
                        var lantern = Place(skins.transform, "BarnLantern", (side * (BossArenaBuilder.HalfWidth - 0.3f)) + (along * postOffset) + (Vector3.up * 3.3f), face);
                        var glow = PlaygroundBuilder.AddLight(lantern.transform, new Vector3(0f, -0.47f, 0.4f), LightType.Point, 8f, 4f, LightShadows.None);
                        glow.color = new Color(1f, 0.72f, 0.4f);
                    }
                }

                if (Mathf.Abs(side.z) > 0.5f)
                {
                    Place(skins.transform, "BarnGable", side * BossArenaBuilder.HalfWidth, face);
                }
            }

            foreach (var x in new[] { -1f, 1f })
            {
                foreach (var z in new[] { -1f, 1f })
                {
                    Place(skins.transform, "BarnPost", new Vector3(x * (BossArenaBuilder.HalfWidth - 0.22f), 0f, z * (BossArenaBuilder.HalfWidth - 0.22f)), Quaternion.identity);
                }
            }

            Place(skins.transform, "BarnRoof", Vector3.zero, Quaternion.identity);
            for (var z = -BossArenaBuilder.HalfWidth + 5f; z < BossArenaBuilder.HalfWidth - 0.01f; z += 5f)
            {
                Place(skins.transform, "BarnTruss", new Vector3(0f, 0f, z), Quaternion.identity);
            }

            foreach (var prop in Props)
            {
                var placed = Place(skins.transform, prop.Model, new Vector3(prop.X, 0f, prop.Z), Quaternion.Euler(0f, prop.Yaw, 0f));
                if (prop.Solid)
                {
                    Solid(placed);
                }
            }

            ScatterStraw(skins.transform);
            foreach (var side in new[] { Vector3.forward, Vector3.back })
            {
                LightShaft(skins.transform, side);
            }

            SkinFloorAndGate(arena);
            SkinBed(arena);
        }

        /// <summary>The Blender dog bed over the gray-box oval (docs/specs/31-goldie-art.md section 3.2), its sherpa lining grown into fleece; the oval keeps its collider and the bed's station.</summary>
        private static void SkinBed(Transform arena)
        {
            var bed = arena.Find("DogBed");
            if (bed == null)
            {
                return;
            }

            foreach (var name in new[] { "Body", "Cushion" })
            {
                var part = bed.Find(name);
                if (part != null && part.TryGetComponent<Renderer>(out var hidden))
                {
                    hidden.enabled = false;
                }
            }

            var model = Place(bed, "DogBed", Vector3.zero, Quaternion.identity);
            model.name = "DogBedModel";
            var fleece = FleeceLayers();
            var renderers = model.GetComponentsInChildren<Renderer>(true);
            foreach (var renderer in renderers)
            {
                renderer.gameObject.layer = bed.gameObject.layer;
                if (renderer.name == "Bolster")
                {
                    FurStack.Append(renderer, fleece);
                }
            }

            model.layer = bed.gameObject.layer;
            var highlight = bed.GetComponent<Golden.Runtime.Interaction.InteractableHighlight>();
            if (highlight != null)
            {
                highlight.Configure(System.Array.FindAll(renderers, r => r.name is "Bolster" or "Cushion" or "Base"));
            }
        }

        /// <summary>Cream sherpa curls a few centimeters deep.</summary>
        internal static Material[] FleeceLayers()
        {
            EnsureFolder();
            return FurStack.Layers(MaterialsFolder, "BedFleeceShell", FleeceLayerCount, m =>
            {
                m.SetColor("_RootColor", PlaygroundBuilder.Hex(0xCBBFA6));
                m.SetColor("_TipColor", PlaygroundBuilder.Hex(0xFBF4E6));
                m.SetColor("_ShadeColor", PlaygroundBuilder.Hex(0xB9A98A));
                m.SetColor("_TranslucencyColor", PlaygroundBuilder.Hex(0xFFF1D6));
                m.SetFloat("_ShellHeight", 0.035f);
                m.SetFloat("_Density", 90f);
                m.SetFloat("_Droop", 0.004f);
                m.SetFloat("_Curl", 1.4f);
                m.SetFloat("_WindStrength", 0f);
                m.SetFloat("_UseVertexOcclusion", 0f);
            });
        }

        /// <summary>Textures and surfaces of the barn's materials, by the names the Blender models give them.</summary>
        internal static void ConfigureMaterials()
        {
            var wood = Texture("BarnWood_Albedo");
            var woodNormal = Texture("BarnWood_Normal", true);
            var hay = Texture("Hay_Albedo");
            var hayNormal = Texture("Hay_Normal", true);
            foreach (var model in Models)
            {
                foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { $"{ModelsFolder}/{model}/Materials" }))
                {
                    var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                    var name = material.name;
                    if (name.StartsWith("BarnBoard", System.StringComparison.Ordinal) || name == "BarnTimber")
                    {
                        Surface(material, wood, woodNormal, 0.12f, 0f);
                    }
                    else if (name == "Hay")
                    {
                        Surface(material, hay, hayNormal, 0.05f, 0f);
                    }
                    else if (name == "StrawBlade")
                    {
                        Surface(material, null, null, 0.1f, 0f);
                        material.SetFloat("_Cull", 0f);
                    }
                    else if (name == "BarnWindowGlass")
                    {
                        Glow(material, new Color(2.2f, 1.9f, 1.3f));
                    }
                    else if (name == "LanternGlow")
                    {
                        Glow(material, new Color(3.2f, 1.9f, 0.8f));
                    }
                    else if (name == "BowlSteel")
                    {
                        Surface(material, null, null, 0.78f, 1f);
                    }
                    else if (name == "BowlWater")
                    {
                        Surface(material, null, null, 0.95f, 0f);
                    }
                    else if (name is "BarnPaintRed" or "BarnPaintCream")
                    {
                        Surface(material, wood, woodNormal, 0.25f, 0f);
                    }
                    else if (name == "BedSuede")
                    {
                        Surface(material, Texture("Suede_Albedo", false, "DogBed"), Texture("Suede_Normal", true, "DogBed"), 0.08f, 0f);
                    }
                    else if (name == "BedFleece")
                    {
                        Surface(material, Texture("Sherpa_Albedo", false, "DogBed"), Texture("Sherpa_Normal", true, "DogBed"), 0.02f, 0f);
                    }
                    else if (name == "BedQuilt")
                    {
                        Surface(material, Texture("Quilt_Albedo", false, "DogBed"), Texture("Quilt_Normal", true, "DogBed"), 0.05f, 0f);
                    }
                    else if (name == "BedPlaid")
                    {
                        Surface(material, Texture("Tartan_Albedo", false, "DogBed"), Texture("Tartan_Normal", true, "DogBed"), 0.05f, 0f);
                        material.SetFloat("_Cull", 0f);
                    }
                    else if (name == "BedEmbroidery")
                    {
                        Surface(material, null, null, 0.55f, 0.6f);
                    }
                    else if (name is "TennisFelt" or "Twine" or "Kibble" or "RopeRed" or "RopeCream" or "RopeBlue" or "BedPiping")
                    {
                        Surface(material, null, null, 0.05f, 0f);
                    }

                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void Surface(Material material, Texture2D? albedo, Texture2D? normal, float smoothness, float metallic)
        {
            material.SetTexture("_BaseMap", albedo);
            material.SetTexture("_BumpMap", normal);
            if (normal != null)
            {
                material.EnableKeyword("_NORMALMAP");
                material.SetFloat("_BumpScale", 1f);
            }
            else
            {
                material.DisableKeyword("_NORMALMAP");
            }

            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            // The barn sits far under the level with no probe of its own: reflecting the level's sky turned the straw blue.
            var reflects = metallic > 0.5f || smoothness > 0.7f;
            material.SetFloat("_EnvironmentReflections", reflects ? 1f : 0f);
            if (reflects)
            {
                material.DisableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
            else
            {
                material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            }
        }

        private static void Glow(Material material, Color emission)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetFloat("_Smoothness", 0.6f);
        }

        private static Texture2D? Texture(string name, bool normal = false, string folder = "Barn")
        {
            var path = $"Assets/Art/Textures/{folder}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                if (importer.textureType != type || importer.wrapMode != TextureWrapMode.Repeat)
                {
                    importer.textureType = type;
                    importer.wrapMode = TextureWrapMode.Repeat;
                    importer.maxTextureSize = 1024;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>The gray-box shell stays for its colliders; only the Blender skin draws.</summary>
        private static void HidePlaceholders(Transform arena)
        {
            foreach (Transform child in arena)
            {
                var name = child.name;
                if (name.StartsWith("Wall", System.StringComparison.Ordinal) || name.StartsWith("Gable", System.StringComparison.Ordinal)
                    || name.StartsWith("Roof", System.StringComparison.Ordinal) || name == "Rafters" || name == "DogFlap")
                {
                    foreach (var renderer in child.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.enabled = false;
                    }
                }
            }
        }

        private static GameObject Place(Transform parent, string model, Vector3 local, Quaternion rotation)
        {
            var path = $"{ModelsFolder}/{model}/{model}.fbx";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                throw new System.InvalidOperationException($"{path} is missing; run art-source/barn/build.py and Golden > Art > Configure Model Imports.");
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.localPosition = local;
            go.transform.localRotation = rotation;
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                renderer.gameObject.layer = PlaygroundBuilder.EnvironmentLayer;
                renderer.shadowCastingMode = model == "StrawTufts" ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            go.layer = PlaygroundBuilder.EnvironmentLayer;
            return go;
        }

        /// <summary>A box collider around a prop's renderers, so the player walks around the hay.</summary>
        private static void Solid(GameObject prop)
        {
            var renderers = prop.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                return;
            }

            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
            }

            var box = prop.AddComponent<BoxCollider>();
            box.center = prop.transform.InverseTransformPoint(bounds.center);
            var size = prop.transform.InverseTransformVector(bounds.size);
            box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * 0.9f;
        }

        /// <summary>Loose straw over the floor, seeded, clear of the bed.</summary>
        private static void ScatterStraw(Transform parent)
        {
            var random = new System.Random(Seed);
            var placed = 0;
            var tries = 0;
            while (placed < StrawPatches && tries++ < 1000)
            {
                var x = ((float)random.NextDouble() * 46f) - 23f;
                var z = ((float)random.NextDouble() * 46f) - 23f;
                var bed = BossArenaBuilder.BedSize;
                if (((x * x) / (bed.x * bed.x / 4f)) + ((z * z) / (bed.z * bed.z / 4f)) < 1.2f)
                {
                    continue;
                }

                Place(parent, "StrawTufts", new Vector3(x, 0.005f, z), Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f));
                placed++;
            }
        }

        /// <summary>A shaft of sunlight from the gable window on <paramref name="side"/> down to the floor where its spot light lands, with motes of dust drifting in it.</summary>
        private static void LightShaft(Transform parent, Vector3 side)
        {
            var window = (side * (BossArenaBuilder.HalfWidth - 0.1f)) + (Vector3.up * 15f);
            var target = -side * (BossArenaBuilder.HalfWidth * 0.4f);
            var direction = (target - window).normalized;
            var across = Vector3.right;
            var corners = new[]
            {
                window - (across * 1.5f) - (Vector3.up * 1f),
                window + (across * 1.5f) - (Vector3.up * 1f),
                window + (across * 1.5f) + (Vector3.up * 1f),
                window - (across * 1.5f) + (Vector3.up * 1f),
            };
            var floorCenter = window + (direction * (window.y / -direction.y));
            var floor = corners.Select(c =>
            {
                var hit = c + (direction * (c.y / -direction.y));
                return floorCenter + ((hit - floorCenter) * 1.35f);
            }).ToArray();
            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var k = 0; k < 4; k++)
            {
                var next = (k + 1) % 4;
                var start = vertices.Count;
                vertices.AddRange(new[] { corners[k], corners[next], floor[next], floor[k] });
                colors.AddRange(new[] { Color.white, Color.white, new Color(1f, 1f, 1f, 0f), new Color(1f, 1f, 1f, 0f) });
                uvs.AddRange(new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f), new Vector2(0f, 0f) });
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = "LightShaft" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            var meshPath = $"{MaterialsFolder}/LightShaft{(side.z > 0f ? "North" : "South")}.asset";
            EnsureFolder();
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(mesh, meshPath);
                existing = mesh;
            }
            else
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
            }

            var go = new GameObject("LightShaft" + (side.z > 0f ? "North" : "South")) { layer = PlaygroundBuilder.EnvironmentLayer };
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = existing;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = ShaftMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            var motes = new GameObject("Motes") { layer = PlaygroundBuilder.EnvironmentLayer };
            motes.transform.SetParent(go.transform, false);
            motes.transform.localPosition = (window + floorCenter) / 2f;
            motes.transform.localRotation = Quaternion.LookRotation(direction, Vector3.up);
            var system = motes.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true;
            main.startLifetime = 12f;
            main.startSpeed = 0.05f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.startColor = new Color(1f, 0.85f, 0.55f, 0.6f);
            main.maxParticles = 220;
            main.prewarm = true;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var emission = system.emission;
            emission.rateOverTime = 18f;
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(3.5f, 2.5f, Vector3.Distance(window, floorCenter) * 0.8f);
            var noise = system.noise;
            noise.enabled = true;
            noise.strength = 0.08f;
            noise.frequency = 0.3f;
            var particles = motes.GetComponent<ParticleSystemRenderer>();
            particles.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/Fx/FxDot.mat");
            particles.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>A soft round puff of cloud with a ragged edge, for the storm's particles (docs/specs/31-goldie-art.md rule 3.4.3).</summary>
        internal static Texture2D SoftPuff()
        {
            const string path = "Assets/Art/Textures/Fx/SoftPuff.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 128;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var random = new System.Random(Seed);
            var lumps = new Vector3[9];
            for (var i = 0; i < lumps.Length; i++)
            {
                lumps[i] = new Vector3((float)random.NextDouble() * 0.5f + 0.25f, (float)random.NextDouble() * 0.5f + 0.25f, 0.18f + ((float)random.NextDouble() * 0.14f));
            }

            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = x / (float)(size - 1);
                    var v = y / (float)(size - 1);
                    var a = 0f;
                    foreach (var lump in lumps)
                    {
                        var d = new Vector2(u - lump.x, v - lump.y).magnitude / lump.z;
                        a = Mathf.Max(a, Mathf.Clamp01(1f - d));
                    }

                    a *= Mathf.Clamp01(1f - (new Vector2(u - 0.5f, v - 0.5f).magnitude * 2f));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, a)));
                }
            }

            texture.Apply();
            System.IO.Directory.CreateDirectory("Assets/Art/Textures/Fx");
            System.IO.File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material ShaftMaterial()
        {
            EnsureFolder();
            var path = $"{MaterialsFolder}/LightShaft.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Golden/LightShaft"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = Shader.Find("Golden/LightShaft");
            material.SetColor("_Color", new Color(1f, 0.82f, 0.52f));
            material.SetFloat("_Intensity", 0.22f);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The straw floor and the gate and vestibule in barn wood, tiled at the textures' real sizes on the gray-box boxes.</summary>
        private static void SkinFloorAndGate(Transform arena)
        {
            var floor = arena.Find("Floor");
            if (floor != null)
            {
                var span = floor.localScale.x;
                floor.GetComponent<MeshRenderer>().sharedMaterial = Tiled("BarnStrawFloor", "Straw", span / StrawMeters, 0.08f);
            }

            var gate = arena.Find("GateEntrance");
            if (gate != null)
            {
                gate.GetComponent<MeshRenderer>().sharedMaterial = Tiled("BarnGate", "BarnWood", 1.5f, 0.12f, 0x8A5A33);
            }

            var vestibule = arena.Find("Vestibule");
            if (vestibule != null)
            {
                var material = Tiled("BarnVestibule", "BarnWood", 2f, 0.12f, 0x6E4A2E);
                foreach (var renderer in vestibule.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = material;
                }
            }
        }

        private static Material Tiled(string name, string texture, float repeats, float smoothness, int tint = 0xFFFFFF)
        {
            EnsureFolder();
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", PlaygroundBuilder.Hex(tint));
            Surface(material, Texture(texture + "_Albedo"), Texture(texture + "_Normal", true), smoothness, 0f);
            material.SetTextureScale("_BaseMap", new Vector2(repeats, repeats));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder(MaterialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/Art/Materials", "Barn");
            }
        }
    }
}
