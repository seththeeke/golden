using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Editor
{
    /// <summary>The house's doors, light fixtures, mirror and wall art (docs/specs/26-house-art.md sections 4.6 to 4.8).</summary>
    public static partial class HouseSkins
    {
        private const string MirrorProbePath = "Assets/Art/Generated/HouseSkins/EntryMirrorProbe.exr";

        /// <summary>The pictures and the model each becomes; <c>PictureSouth1</c>, between the dog and the bin, becomes the dry-erase board.</summary>
        private static readonly (string Piece, string Model)[] Art =
        {
            ("FireplacePainting", "FireplacePainting"),
            ("PictureWest1", "PictureWest1"),
            ("PictureWest2", "PictureWest2"),
            ("PictureEast1", "PictureEast1"),
            ("PictureEast2", "PictureEast2"),
            ("PictureEast3", "PictureEast3"),
            ("PictureSouth1", "DryEraseBoard"),
        };

        private static void BuildFixtures(Scene scene, Transform root)
        {
            BuildDoors(scene, Group(root, "SkinDoors"));
            BuildLights(scene, Group(root, "SkinLights"));
            var decor = Group(root, "SkinWallArt");
            BuildMirror(scene, decor);
            foreach (var (piece, model) in Art)
            {
                ModelOver(decor, Require(scene, "Decor/" + piece), model);
                var material = AssetDatabase.LoadAssetAtPath<Material>($"{ModelsFolder}/{model}/Materials/Art_{model}.mat");
                if (material != null)
                {
                    material.SetTexture("_BaseMap", Texture($"Art_{model}_Albedo"));
                    material.SetColor("_BaseColor", Color.white);
                    material.SetFloat("_Smoothness", model == "DryEraseBoard" ? 0.62f : 0.12f);
                    EditorUtility.SetDirty(material);
                }
            }
        }

        private static void BuildDoors(Scene scene, Transform parent)
        {
            foreach (var (leaf, mirror) in new[] { ("FrontDoorWest", false), ("FrontDoorEast", true) })
            {
                var door = Require(scene, "House/Entry/" + leaf);
                var pull = Require(scene, $"House/Entry/{leaf}Pull");
                var skin = SkinAt(parent, leaf, door.transform, door.GetComponent<Renderer>(), pull.GetComponent<Renderer>());
                AddModel(skin, ModelPath("FrontDoor"), Vector3.zero, Quaternion.identity, new Vector3(mirror ? -1f : 1f, 1f, 1f));
            }

            foreach (Transform child in Require(scene, "House/GreatRoom").transform)
            {
                if (child.name.StartsWith("Door", System.StringComparison.Ordinal) && child.Find("Leaf") != null)
                {
                    var skin = SkinAt(parent, child.name, child, RenderersUnder(child.gameObject));
                    AddModel(skin, ModelPath("InteriorDoor"), Vector3.zero, Quaternion.identity, new Vector3(child.position.x > 0f ? -1f : 1f, 1f, 1f));
                }
            }
        }

        private static void BuildLights(Scene scene, Transform parent)
        {
            foreach (Transform fixture in Require(scene, "Lighting").transform)
            {
                if (fixture.name.Contains("Downlight") && fixture.Find("Trim") != null)
                {
                    ModelOver(parent, fixture.gameObject, "Downlight");
                }
                else if (fixture.name.StartsWith("ChimneyLight", System.StringComparison.Ordinal))
                {
                    ModelOver(parent, fixture.gameObject, "WallSconce");
                }
            }

            ModelOver(parent, Require(scene, "Decor/EntryChandelier"), "EntryChandelier");
            for (var i = 1; i <= 5; i++)
            {
                var ring = Find(scene, $"Decor/RingChandelier{i}");
                if (ring != null)
                {
                    ModelOver(parent, ring, "RingChandelier");
                }
            }

            Glow($"{ModelsFolder}/Downlight/Materials/DownlightLens.mat");
            Glow($"{ModelsFolder}/WallSconce/Materials/SconceGlow.mat");
            Glow($"{ModelsFolder}/RingChandelier/Materials/BulbGlow.mat");
        }

        /// <summary>Gives a model's glow material the recessed lights' warm emission (docs/specs/23-house-graybox.md rule 3.10.2).</summary>
        private static void Glow(string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                return;
            }

            var warm = PlaygroundBuilder.Hex(0xFFE2B8);
            material.SetColor("_BaseColor", warm);
            material.SetColor("_EmissionColor", warm * Mathf.Pow(2f, 0.5f));
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
        }

        /// <summary>The mirror's brass frame, its glass in a true mirror material, and a baked box-projected probe of the entry for it to reflect.</summary>
        private static void BuildMirror(Scene scene, Transform parent)
        {
            var mirror = Require(scene, "Decor/EntryMirror");
            var skin = ModelOver(parent, mirror, "MirrorFrame");
            var face = mirror.transform.Find("Face");
            var glass = new GameObject("Glass");
            glass.transform.SetParent(skin.transform, false);
            glass.transform.SetPositionAndRotation(face.position + (face.forward * 0.006f), face.rotation);
            glass.AddComponent<MeshFilter>().sharedMesh = face.GetComponent<MeshFilter>().sharedMesh;
            var renderer = glass.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = LitMaterial("MirrorGlass", 0xE9EEF1, 0.98f, 1f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;

            var probeObject = new GameObject("EntryMirrorProbe");
            probeObject.transform.SetParent(parent, false);
            probeObject.transform.position = new Vector3(0f, 1.7f, -10.9f);
            var probe = probeObject.AddComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Baked;
            probe.boxProjection = true;
            probe.size = new Vector3(4.4f, 6.4f, 3.8f);
            probe.center = new Vector3(0f, 1.35f, 0.1f);
            probe.resolution = 512;
            probe.importance = 2;
            probe.hdr = true;
        }

        /// <summary>Marks every skin reflection-probe static, so the entry probe sees the finished house, then bakes it.</summary>
        private static void BakeMirrorProbe(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.ReflectionProbeStatic);
            }

            var probe = root.GetComponentInChildren<ReflectionProbe>();
            if (probe == null)
            {
                return;
            }

            probe.mode = ReflectionProbeMode.Baked;
            Lightmapping.BakeReflectionProbe(probe, MirrorProbePath);
            AssetDatabase.ImportAsset(MirrorProbePath);
            probe.mode = ReflectionProbeMode.Custom;
            probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Texture>(MirrorProbePath);
        }
    }
}
