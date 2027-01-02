using Golden.Presentation.Hair;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// What Goldie throws around (docs/specs/29-goldie-art.md rule 3.3.5): dust at her feet, shockwaves when she barks and roars, fur
    /// shed as she runs and shakes, dirt and hair flung from her digging, hair puffs as she hurls, and sparkles when she gives up. Hair
    /// is the hair field's own chunks, so what she sheds is the fur the player collects; the rest are three particle systems in world space.
    /// </summary>
    internal sealed class GoldieFx
    {
        private readonly Transform _root;
        private readonly HairVisualConfig? _hair;
        private readonly ParticleSystem? _dust;
        private readonly ParticleSystem? _dirt;
        private readonly ParticleSystem? _ring;
        private readonly ParticleSystem? _sparkle;

        public GoldieFx(Transform root, Material? dot, Material? ring, Material? sparkle, HairVisualConfig? hair)
        {
            _root = root;
            _hair = hair;
            _dust = dot == null ? null : System("GoldieDust", dot, 400, 1.2f, -0.05f, ParticleSystemRenderMode.Billboard);
            _dirt = dot == null ? null : System("GoldieDirt", dot, 500, 1.1f, 1.6f, ParticleSystemRenderMode.Billboard);
            _ring = ring == null ? null : System("GoldieShockwave", ring, 12, 0.7f, 0f, ParticleSystemRenderMode.HorizontalBillboard);
            _sparkle = sparkle == null ? null : System("GoldieSparkle", sparkle, 200, 1.6f, -0.15f, ParticleSystemRenderMode.Billboard);
        }

        /// <summary>A puff of dust where a paw lands or she thumps down.</summary>
        public void Dust(Vector3 at, float scale, int count = 6)
        {
            if (_dust == null)
            {
                return;
            }

            for (var i = 0; i < count; i++)
            {
                _dust.Emit(new ParticleSystem.EmitParams
                {
                    position = at + (Random.insideUnitSphere * 0.1f * scale) + (Vector3.up * 0.05f * scale),
                    velocity = ((Random.insideUnitSphere * 0.6f) + (Vector3.up * 0.35f)) * scale,
                    startSize = Random.Range(0.25f, 0.5f) * scale,
                    startColor = new Color(0.55f, 0.42f, 0.28f, 0.35f),
                    startLifetime = Random.Range(0.6f, 1.2f),
                }, 1);
            }
        }

        /// <summary>Dirt and hair flung back between her legs as she digs.</summary>
        public void Dig(Vector3 paws, Vector3 backward, float scale)
        {
            if (_dirt != null)
            {
                for (var i = 0; i < 10; i++)
                {
                    _dirt.Emit(new ParticleSystem.EmitParams
                    {
                        position = paws + (Random.insideUnitSphere * 0.08f * scale),
                        velocity = ((backward * Random.Range(1.5f, 3.2f)) + (Vector3.up * Random.Range(1.5f, 3f)) + (Random.insideUnitSphere * 0.8f)) * Mathf.Sqrt(scale),
                        startSize = Random.Range(0.04f, 0.1f) * scale,
                        startColor = Color.Lerp(new Color(0.32f, 0.2f, 0.11f, 0.9f), new Color(0.5f, 0.35f, 0.2f, 0.9f), Random.value),
                        startLifetime = Random.Range(0.6f, 1.1f),
                    }, 1);
                }
            }

            Hair(paws, scale, 2, 0.25f);
        }

        /// <summary>A shockwave ring spreading from <paramref name="at"/> over the floor, with dust thrown out under it.</summary>
        public void Shockwave(Vector3 at, float scale, Color color, float size)
        {
            if (_ring != null)
            {
                _ring.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(at.x, at.y + 0.05f, at.z),
                    startSize = size * scale,
                    startColor = color,
                    startLifetime = 0.7f,
                    velocity = Vector3.zero,
                }, 1);
            }

            if (_dust != null)
            {
                for (var i = 0; i < 24; i++)
                {
                    var a = i / 24f * Mathf.PI * 2f;
                    var dir = new Vector3(Mathf.Cos(a), 0.15f, Mathf.Sin(a));
                    _dust.Emit(new ParticleSystem.EmitParams
                    {
                        position = at + (dir * 0.3f * scale),
                        velocity = dir * 3f * scale,
                        startSize = Random.Range(0.35f, 0.6f) * scale,
                        startColor = new Color(0.6f, 0.46f, 0.3f, 0.3f),
                        startLifetime = Random.Range(0.6f, 0.9f),
                    }, 1);
                }
            }
        }

        /// <summary>Fur shed at <paramref name="at"/>: the hair field's chunks, tumbling and falling.</summary>
        public void Hair(Vector3 at, float scale, int count, float spread)
        {
            if (_hair == null)
            {
                return;
            }

            HairField.For(_root.gameObject).EmitAt(at, Mathf.Clamp(0.07f * scale, 0.05f, 0.5f), count, _hair, null, spread * scale);
        }

        /// <summary>Golden and pink sparkles rising around her.</summary>
        public void Sparkle(Vector3 at, float scale, int count, Color color)
        {
            if (_sparkle == null)
            {
                return;
            }

            for (var i = 0; i < count; i++)
            {
                _sparkle.Emit(new ParticleSystem.EmitParams
                {
                    position = at + (Random.insideUnitSphere * 0.4f * scale),
                    velocity = (Vector3.up * Random.Range(0.3f, 0.9f)) + (Random.insideUnitSphere * 0.3f),
                    startSize = Random.Range(0.08f, 0.18f) * Mathf.Sqrt(scale),
                    startColor = color,
                    startLifetime = Random.Range(0.8f, 1.6f),
                }, 1);
            }
        }

        private ParticleSystem System(string name, Material material, int max, float life, float gravity, ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.maxParticles = max;
            main.startLifetime = life;
            main.startSpeed = 0f;
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = mode == ParticleSystemRenderMode.HorizontalBillboard
                ? new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.1f, 1f, 1f))
                : new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.6f, 1f, 1.2f));
            var color = system.colorOverLifetime;
            color.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) }, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            color.color = gradient;
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 12f;
            drag.dampen = 0.06f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = mode;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            system.Play();
            return system;
        }
    }
}
