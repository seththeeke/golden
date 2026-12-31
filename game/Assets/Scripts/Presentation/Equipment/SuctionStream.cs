using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Equipment
{
    /// <summary>A pooled stream of golden hair bits drawn from the touched piles into a tool's tip (docs/specs/16-equipment-tiers.md rule 3.5.3). Particles emit around each source and a <see cref="ParticleSystemForceField"/> at the tip pulls and spins them in; a particle within 0.08 m of the tip, or past it, dies.</summary>
    public sealed class SuctionStream
    {
        private const int MaxParticles = 400;
        private const float ParticleSize = 0.012f;
        private const float SizeSpread = 0.6f;
        private const float KillRadiusMeters = 0.08f;
        private const float PassKillMeters = 0.25f;
        private const float ShrinkMeters = 0.6f;
        private const float LifetimeSeconds = 4f;
        private const float SourceSpreadMeters = 0.18f;
        private const float SourceFlattenY = 0.35f;
        private const float LiftSpeed = 0.6f;
        private const float LiftSpread = 0.4f;
        private const float ScatterSpeed = 0.35f;
        private const float TumbleDegreesPerSecond = 540f;
        private const float FieldRangeMeters = 15f;
        private const float FieldDrag = 1.2f;
        private const float VortexAttraction = 0.6f;
        private const float SpeedPerSqrtGravity = 2.2f;
        private const float MinSpeedLimit = 3f;
        private const float LimitDampen = 0.25f;
        private const float NoiseStrength = 0.6f;
        private const float NoiseFrequency = 1.5f;
        private const float NoiseScroll = 0.6f;
        private const uint SeedMask = 1023u;

        private readonly GameObject _systemObject;
        private readonly GameObject _fieldObject;
        private readonly ParticleSystem _system;
        private readonly ParticleSystemForceField _field;
        private readonly ParticleSystem.Particle[] _buffer = new ParticleSystem.Particle[MaxParticles];
        private readonly float _emissionPerSecond;
        private readonly bool _shrinkOnArrival;
        private float _emitDebt;
        private int _nextSource;

        /// <summary>Builds the stream's particle system and force field under <paramref name="parent"/> on <paramref name="layer"/>. <paramref name="gravity"/> is the field's pull toward the tip, <paramref name="vortex"/> its spin around the tip's forward axis; with <paramref name="shrinkOnArrival"/> each bit shrinks to nothing as it nears the tip.</summary>
        public SuctionStream(Transform parent, Material? hair, int layer, float emissionPerSecond, float gravity, float vortex, bool shrinkOnArrival)
        {
            _emissionPerSecond = Mathf.Max(0f, emissionPerSecond);
            _shrinkOnArrival = shrinkOnArrival;

            _fieldObject = new GameObject("SuctionField");
            _fieldObject.layer = layer;
            _fieldObject.transform.SetParent(parent, false);
            _field = _fieldObject.AddComponent<ParticleSystemForceField>();
            _field.shape = ParticleSystemForceFieldShape.Sphere;
            _field.startRange = 0f;
            _field.endRange = FieldRangeMeters;
            _field.gravity = gravity;
            _field.gravityFocus = 0f;
            _field.rotationSpeed = vortex;
            _field.rotationAttraction = vortex > 0f ? VortexAttraction : 0f;
            _field.drag = FieldDrag;
            _field.multiplyDragByParticleSize = false;
            _field.multiplyDragByParticleVelocity = true;

            _systemObject = new GameObject("SuctionStream");
            _systemObject.layer = layer;
            _systemObject.transform.SetParent(parent, false);
            _system = _systemObject.AddComponent<ParticleSystem>();
            _system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = _system.main;
            main.duration = 1f;
            main.loop = true;
            main.playOnAwake = false;
            main.startLifetime = LifetimeSeconds;
            main.startSpeed = 0f;
            main.startSize = ParticleSize;
            main.startRotation3D = true;
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.scalingMode = ParticleSystemScalingMode.Shape;
            main.maxParticles = MaxParticles;

            var emission = _system.emission;
            emission.enabled = false;
            var shape = _system.shape;
            shape.enabled = false;

            var external = _system.externalForces;
            external.enabled = true;
            external.influenceFilter = ParticleSystemGameObjectFilter.List;
            external.AddInfluence(_field);

            var limit = _system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = Mathf.Max(MinSpeedLimit, SpeedPerSqrtGravity * Mathf.Sqrt(Mathf.Max(0f, gravity)));
            limit.dampen = LimitDampen;

            var noise = _system.noise;
            noise.enabled = true;
            noise.strength = NoiseStrength;
            noise.frequency = NoiseFrequency;
            noise.scrollSpeed = NoiseScroll;
            noise.quality = ParticleSystemNoiseQuality.Low;

            var renderer = _systemObject.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = CubeMesh();
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            if (hair != null)
            {
                renderer.sharedMaterial = hair;
            }

            _system.Play();
        }

        /// <summary>Live hair particles.</summary>
        public int ParticleCount => _system.particleCount;

        /// <summary>Moves the field to <paramref name="tip"/>, emits around each of <paramref name="sources"/> while <paramref name="collecting"/>, and kills or shrinks particles at the tip.</summary>
        public void Tick(float deltaSeconds, bool collecting, IReadOnlyList<Vector3> sources, Transform tip)
        {
            var tipPosition = tip.position;
            var tipForward = tip.forward;
            _fieldObject.transform.SetPositionAndRotation(tipPosition, Quaternion.FromToRotation(Vector3.up, tipForward));

            if (collecting && sources.Count > 0 && _emissionPerSecond > 0f)
            {
                _emitDebt += _emissionPerSecond * deltaSeconds;
                var count = Mathf.FloorToInt(_emitDebt);
                _emitDebt -= count;
                for (var i = 0; i < count && _system.particleCount < MaxParticles; i++)
                {
                    _nextSource = (_nextSource + 1) % sources.Count;
                    Emit(sources[_nextSource], tipPosition);
                }
            }
            else
            {
                _emitDebt = 0f;
            }

            Arrive(tipPosition, tipForward);
        }

        /// <summary>Removes every particle at once.</summary>
        public void Clear()
        {
            _system.Clear(true);
            _emitDebt = 0f;
        }

        /// <summary>Destroys the stream's objects.</summary>
        public void Dispose()
        {
            if (_systemObject != null)
            {
                Object.Destroy(_systemObject);
            }

            if (_fieldObject != null)
            {
                Object.Destroy(_fieldObject);
            }
        }

        private void Emit(Vector3 source, Vector3 tipPosition)
        {
            var offset = Random.insideUnitSphere * SourceSpreadMeters;
            offset.y *= SourceFlattenY;
            var position = source + offset;
            var toward = (tipPosition - position).normalized;
            var velocity = (Vector3.up * (LiftSpeed + (Random.value * LiftSpread))) + (Random.insideUnitSphere * ScatterSpeed) + (toward * ScatterSpeed);
            var seed = (uint)Random.Range(0, int.MaxValue);
            var emit = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = BaseSize(seed),
                startLifetime = LifetimeSeconds,
                rotation3D = new Vector3(Random.value * 360f, Random.value * 360f, Random.value * 360f),
                angularVelocity3D = Random.insideUnitSphere * TumbleDegreesPerSecond,
                randomSeed = seed,
                applyShapeToPosition = false,
            };
            _system.Emit(emit, 1);
        }

        /// <summary>Kills particles at or past the tip and, with shrinking on, scales the rest down as they near it.</summary>
        private void Arrive(Vector3 tipPosition, Vector3 tipForward)
        {
            var count = _system.GetParticles(_buffer);
            if (count == 0)
            {
                return;
            }

            for (var i = 0; i < count; i++)
            {
                var particle = _buffer[i];
                var toTip = tipPosition - particle.position;
                var distance = toTip.magnitude;
                var passed = distance < PassKillMeters && (Vector3.Dot(particle.velocity, toTip) < 0f || Vector3.Dot(-toTip, tipForward) < 0f);
                if (distance < KillRadiusMeters || passed)
                {
                    particle.remainingLifetime = 0f;
                }
                else if (_shrinkOnArrival)
                {
                    particle.startSize = BaseSize(particle.randomSeed) * Mathf.Clamp01((distance - KillRadiusMeters) / ShrinkMeters);
                }

                _buffer[i] = particle;
            }

            _system.SetParticles(_buffer, count);
        }

        /// <summary>A bit's size, fixed by its seed so shrinking can return to it.</summary>
        private static float BaseSize(uint seed) => ParticleSize * (1f - (SizeSpread / 2f) + (SizeSpread * (seed & SeedMask) / SeedMask));

        /// <summary>The built-in cube mesh, read from a throwaway primitive.</summary>
        private static Mesh CubeMesh()
        {
            var probe = GameObject.CreatePrimitive(PrimitiveType.Cube);
            var mesh = probe.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(probe);
            return mesh;
        }
    }
}
