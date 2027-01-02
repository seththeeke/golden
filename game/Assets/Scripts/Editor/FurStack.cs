using System;
using UnityEditor;
using UnityEngine;

namespace Golden.Editor
{
    /// <summary>Shell fur on an ordinary renderer (docs/specs/31-goldie-art.md rule 3.3.3): one <c>Golden/HairShell</c> material per layer, appended after the renderer's own, so Unity draws its last submesh once more per layer.</summary>
    internal static class FurStack
    {
        /// <summary>Writes or updates <paramref name="count"/> layer materials <c>&lt;prefix&gt;1</c>..<c>&lt;prefix&gt;N</c> under <paramref name="folder"/>, each configured by <paramref name="configure"/> and then given its layer.</summary>
        internal static Material[] Layers(string folder, string prefix, int count, Action<Material> configure)
        {
            var layers = new Material[count];
            for (var k = 1; k <= count; k++)
            {
                var path = $"{folder}/{prefix}{k}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Golden/HairShell"));
                    AssetDatabase.CreateAsset(material, path);
                }

                material.shader = Shader.Find("Golden/HairShell");
                configure(material);
                material.SetFloat("_ShellLayer", k / (float)count);
                material.SetFloat("_SuctionResponse", 0f);
                material.enableInstancing = false;
                EditorUtility.SetDirty(material);
                layers[k - 1] = material;
            }

            return layers;
        }

        /// <summary>The renderer's own materials followed by <paramref name="layers"/>.</summary>
        internal static void Append(Renderer renderer, Material[] layers)
        {
            var own = renderer.sharedMaterials;
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
            var keep = mesh != null ? Math.Min(own.Length, mesh.subMeshCount) : own.Length;
            var all = new Material[keep + layers.Length];
            Array.Copy(own, all, keep);
            Array.Copy(layers, 0, all, keep, layers.Length);
            renderer.sharedMaterials = all;
        }
    }
}
