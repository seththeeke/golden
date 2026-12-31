using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Editor
{
    /// <summary>
    /// The house's daylight, recessed lights and bloom (docs/specs/23-house-graybox.md rules 3.7 and 3.10, with the chimney wall lights of rule 3.10.6), applied under the
    /// <c>Lighting</c> root that <c>PlaygroundBuilder.BuildSun</c> returns. Nothing here changes a playground asset.
    /// </summary>
    internal static class HouseLighting
    {
        public const string VolumePath = "Assets/Config/House/HouseVolume.asset";
        public const string EmissiveName = "HouseEmissive";

        private const float Ceiling = 6.096f;
        private const float RecessDepth = 0.02f;

        // Rule 3.10.2: wider, softer downlights.
        private const float SpotAngle = 170f;
        private const float InnerSpotAngle = 150f;
        private const float Range = 10f;
        private const float Intensity = 6f;

        // Rule 3.10.1: the sun turned lower and toward the room.
        private const float SunIntensity = 2.6f;

        // Rule 3.10.3: the house's bloom.
        private const float BloomThreshold = 1.4f;
        private const float BloomIntensity = 0.15f;

        // Rule 3.10.6: the chimney wall lights.
        private const string FramePath = PlaygroundBuilder.ArtFolder + "/Frame.mat";
        private const float WallLightX = 2.0f;
        private const float WallLightY = 3.6576f;
        private const float WallLightZ = 5.3864f;
        private const float WallLightWidth = 0.15f;
        private const float WallLightHeight = 0.3f;
        private const float WallLightDepth = 0.2f;
        private const float WallLightDisc = 0.12f;
        private const float WallLightDiscThickness = 0.01f;
        private const float WallLightSpotAngle = 80f;
        private const float WallLightInnerSpotAngle = 50f;
        private const float WallLightRange = 6f;
        private const float WallLightIntensity = 5f;

        /// <summary>Rule 3.7.1: the Great Room's rows, south first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] Rows = { -6.858f, -3.5052f, -0.1524f, 3.2004f };

        /// <summary>Rule 3.7.1: the Great Room's columns, west first.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly float[] Columns = { -8.382f, -5.0292f, -1.6764f, 1.6764f, 5.0292f, 8.382f };

        /// <summary>Sets the sun, adds the 26 downlights and the two chimney wall lights, and points the volume at <c>HouseVolume.asset</c>.</summary>
        internal static void Build(Transform lighting)
        {
            var sun = lighting.Find("Sun");
            if (sun == null)
            {
                throw new System.InvalidOperationException("Lighting has no Sun; PlaygroundBuilder.BuildSun builds it.");
            }

            sun.rotation = Quaternion.Euler(24f, 160f, 0f);
            sun.GetComponent<Light>().intensity = SunIntensity;

            // Rule 3.10.5: a brighter ambient stands in for the light a real room bounces back onto its ceiling and upper walls.
            RenderSettings.ambientSkyColor = PlaygroundBuilder.Hex(0x9AA0A8);
            RenderSettings.ambientEquatorColor = PlaygroundBuilder.Hex(0x8A8276);
            RenderSettings.ambientGroundColor = PlaygroundBuilder.Hex(0x4A4238);

            var trim = EmissiveMaterial();
            var y = Ceiling - RecessDepth;
            var index = 1;
            foreach (var z in Rows)
            {
                foreach (var x in Columns)
                {
                    Downlight(lighting, $"GreatRoomDownlight{index++:00}", new Vector3(x, y, z), trim);
                }
            }

            // Rule 3.10.4: the entry's two downlights, either side of its chandelier.
            Downlight(lighting, "EntryDownlightWest", new Vector3(-1.1f, y, -10.8204f), trim);
            Downlight(lighting, "EntryDownlightEast", new Vector3(1.1f, y, -10.8204f), trim);

            // Rule 3.10.6: the wall lights on each side of the chimney.
            var frame = AssetDatabase.LoadAssetAtPath<Material>(FramePath);
            if (frame == null)
            {
                throw new System.InvalidOperationException($"{FramePath} is missing; rebuild the playground and the house's materials first.");
            }

            WallLight(lighting, "ChimneyLightWest", new Vector3(-WallLightX, WallLightY, WallLightZ), frame, trim);
            WallLight(lighting, "ChimneyLightEast", new Vector3(WallLightX, WallLightY, WallLightZ), frame, trim);

            var volume = lighting.Find("Volume");
            if (volume == null)
            {
                throw new System.InvalidOperationException("Lighting has no Volume; PlaygroundBuilder.BuildSun builds it.");
            }

            volume.GetComponent<Volume>().sharedProfile = HouseVolume();
        }

        /// <summary>
        /// The playground's downlight (rule 3.7.3): a glowing 0.2 m trim disc and a spot light pointing straight down, under
        /// <paramref name="lighting"/> at the local <paramref name="position"/>. The kitchen's lights (rule 3.18.5) use it too.
        /// </summary>
        internal static void Downlight(Transform lighting, string name, Vector3 position, Material trim)
        {
            var fixture = PlaygroundBuilder.Fixture(lighting, name, position);
            PlaygroundBuilder.Glow(PlaygroundBuilder.Part(PrimitiveType.Cylinder, "Trim", fixture, new Vector3(0f, 0.01f, 0f), new Vector3(0.2f, 0.01f, 0.2f), trim));
            var spot = PlaygroundBuilder.AddLight(fixture, Vector3.zero, LightType.Spot, Range, Intensity, LightShadows.None);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.spotAngle = SpotAngle;
            spot.innerSpotAngle = InnerSpotAngle;
        }

        /// <summary>
        /// A chimney wall light (rule 3.10.6): a <c>Frame.mat</c> box against the north wall, a glowing disc on its underside and a spot light
        /// below the disc pointing straight down.
        /// </summary>
        private static void WallLight(Transform lighting, string name, Vector3 position, Material frame, Material disc)
        {
            var fixture = PlaygroundBuilder.Fixture(lighting, name, position);
            PlaygroundBuilder.Part(PrimitiveType.Cube, "Body", fixture, Vector3.zero, new Vector3(WallLightWidth, WallLightHeight, WallLightDepth), frame);
            var underside = -WallLightHeight / 2f;
            // A cylinder primitive is 2 units tall, so half the thickness is its y scale.
            PlaygroundBuilder.Glow(PlaygroundBuilder.Part(
                PrimitiveType.Cylinder,
                "Disc",
                fixture,
                new Vector3(0f, underside - (WallLightDiscThickness / 2f), 0f),
                new Vector3(WallLightDisc, WallLightDiscThickness / 2f, WallLightDisc),
                disc));
            var spot = PlaygroundBuilder.AddLight(fixture, new Vector3(0f, underside - WallLightDiscThickness, 0f), LightType.Spot, WallLightRange, WallLightIntensity, LightShadows.None);
            spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            spot.spotAngle = WallLightSpotAngle;
            spot.innerSpotAngle = WallLightInnerSpotAngle;
        }

        /// <summary>
        /// <c>HouseEmissive.mat</c> (rule 3.10.2): URP Lit with emission <c>#FFE2B8</c> at HDR intensity 0.5, that is the color times 2^0.5.
        /// The house owns it, so its emission is set on every rebuild; it is created only when missing.
        /// </summary>
        private static Material EmissiveMaterial()
        {
            var color = PlaygroundBuilder.Hex(0xFFE2B8);
            var path = $"{PlaygroundBuilder.ArtFolder}/{EmissiveName}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = PlaygroundBuilder.LitMaterial(EmissiveName, color);
            }

            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * Mathf.Pow(2f, 0.5f));
            // URP keeps _EMISSION on only while the emission mode is realtime direct (lesson 28).
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// <c>HouseVolume.asset</c> (rule 3.10.3): created once as a copy of the playground's profile, each override its own sub-asset,
        /// then bloom threshold 1.4 and intensity 0.15 on every rebuild.
        /// </summary>
        private static VolumeProfile HouseVolume()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumePath);
            if (profile == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PlaygroundBuilder.VolumeProfilePath);
                if (source == null)
                {
                    throw new System.InvalidOperationException($"{PlaygroundBuilder.VolumeProfilePath} is missing; rebuild the playground first.");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(VolumePath)!);
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumePath);
                foreach (var component in source.components)
                {
                    var copy = Object.Instantiate(component);
                    copy.name = component.GetType().Name;
                    copy.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                    profile.components.Add(copy);
                    AssetDatabase.AddObjectToAsset(copy, profile);
                }
            }

            if (!profile.TryGet<UnityEngine.Rendering.Universal.Bloom>(out var bloom))
            {
                bloom = profile.Add<UnityEngine.Rendering.Universal.Bloom>(false);
                bloom.name = nameof(UnityEngine.Rendering.Universal.Bloom);
                bloom.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(bloom, profile);
            }

            bloom.active = true;
            bloom.threshold.Override(BloomThreshold);
            bloom.intensity.Override(BloomIntensity);
            EditorUtility.SetDirty(bloom);
            EditorUtility.SetDirty(profile);
            return profile;
        }
    }
}
