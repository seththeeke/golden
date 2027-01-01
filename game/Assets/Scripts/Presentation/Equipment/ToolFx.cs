using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>The effect materials' shapes (docs/specs/27-tool-art.md section 4.1): the four shapes of <c>Golden/FxGlow</c> and the <c>Golden/VortexSwirl</c> surface.</summary>
    public enum FxKind
    {
        DOT,
        RING,
        SPARKLE,
        STREAK,
        VORTEX,
    }

    /// <summary>Builders for the utensils' particle systems, meshes and lights (docs/specs/27-tool-art.md section 4.1).</summary>
    internal static class ToolFx
    {
        /// <summary>A world-space particle system emitted by hand, drawing <paramref name="material"/>; stretched systems draw along their velocity.</summary>
        internal static ParticleSystem System(string name, Transform parent, int layer, Material material, int maxParticles, bool stretched, bool fade = true, bool shrink = false)
        {
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = maxParticles;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            if (fade)
            {
                var color = system.colorOverLifetime;
                color.enabled = true;
                var gradient = new Gradient();
                gradient.SetKeys(
                    new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                    new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.8f, 0.6f), new GradientAlphaKey(0f, 1f) });
                color.color = gradient;
            }

            if (shrink)
            {
                var size = system.sizeOverLifetime;
                size.enabled = true;
                size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.04f));
            }

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (stretched)
            {
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.velocityScale = 0.06f;
                renderer.lengthScale = 1.5f;
            }

            system.Play();
            return system;
        }

        /// <summary>Emits one particle.</summary>
        internal static void Emit(ParticleSystem system, Vector3 position, Vector3 velocity, float size, Color color, float lifetime)
        {
            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startColor = color,
                startLifetime = lifetime,
                applyShapeToPosition = false,
            };
            system.Emit(emit, 1);
        }

        /// <summary>A runtime copy of <paramref name="template"/> tinted <paramref name="color"/>.</summary>
        internal static Material Tint(Material template, Color color)
        {
            var material = new Material(template);
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            return material;
        }

        /// <summary>A cone along +Z, 1 m long, its mouth 0.12 m across at z = 0 flaring to 1 m at z = 1; u runs round it, v along it.</summary>
        internal static Mesh Cone(int segments = 40, int rings = 16)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var r = 0; r <= rings; r++)
            {
                var v = r / (float)rings;
                var radius = Mathf.Lerp(0.06f, 0.5f, Mathf.Pow(v, 0.7f));
                for (var k = 0; k <= segments; k++)
                {
                    var u = k / (float)segments;
                    var a = u * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, v));
                    uvs.Add(new Vector2(u, v));
                }
            }

            Grid(triangles, rings, segments);
            return MeshOf("FxCone", vertices, uvs, triangles);
        }

        /// <summary>A flat disk 2 m across with a hole a quarter of its radius, lying in XZ; u runs round it, v out from the hole.</summary>
        internal static Mesh Disk(int segments = 64, int rings = 10)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (var r = 0; r <= rings; r++)
            {
                var v = r / (float)rings;
                var radius = Mathf.Lerp(0.25f, 1f, v);
                for (var k = 0; k <= segments; k++)
                {
                    var u = k / (float)segments;
                    var a = u * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                    uvs.Add(new Vector2(u, v));
                }
            }

            Grid(triangles, rings, segments);
            return MeshOf("FxDisk", vertices, uvs, triangles);
        }

        /// <summary>A point light under <paramref name="parent"/>, off until the caller raises it.</summary>
        internal static Light PointLight(Transform parent, Color color, float range)
        {
            var go = new GameObject("FxLight");
            go.transform.SetParent(parent, false);
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = 0f;
            light.shadows = LightShadows.None;
            return light;
        }

        private static void Grid(List<int> triangles, int rings, int segments)
        {
            var stride = segments + 1;
            for (var r = 0; r < rings; r++)
            {
                for (var k = 0; k < segments; k++)
                {
                    var a = (r * stride) + k;
                    var b = a + stride;
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                }
            }
        }

        private static Mesh MeshOf(string name, List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
