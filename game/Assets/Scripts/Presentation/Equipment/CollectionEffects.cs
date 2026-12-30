using System;
using Golden.Core.Collection;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>Golden strands that fly from each touched pile to the tool tip on each use (docs/specs/05-collection-and-equipment.md rule 3.6.4).</summary>
    public sealed class CollectionEffects : MonoBehaviour, IGameRootConsumer
    {
        private const int PoolSize = 8;
        private const float TravelSeconds = 0.25f;
        private const float RiseMeters = 0.3f;
        private const float StrandWidth = 0.005f;
        private const float StrandLength = 0.08f;

        [SerializeField] private HeldToolView? tool;
        [SerializeField] private Material? hairMaterial;

        private readonly MeshRenderer[] _strands = new MeshRenderer[PoolSize];
        private readonly Vector3[] _starts = new Vector3[PoolSize];
        private readonly float[] _elapsed = new float[PoolSize];
        private readonly bool[] _active = new bool[PoolSize];
        private GameSession? _session;
        private IDisposable? _toolUsed;
        private bool _built;

        /// <summary>The number of strands currently travelling.</summary>
        public int ActiveEffectCount
        {
            get
            {
                var count = 0;
                for (var i = 0; i < PoolSize; i++)
                {
                    if (_active[i])
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _toolUsed?.Dispose();
            _session = session;
            _toolUsed = session.Events.Subscribe<ToolUsed>(OnToolUsed);
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(HeldToolView? tool, Material? hairMaterial)
        {
            this.tool = tool;
            this.hairMaterial = hairMaterial;
        }

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            var pool = PrimitiveFactory.Empty("Strands", transform, Vector3.zero);
            for (var i = 0; i < PoolSize; i++)
            {
                var strand = PrimitiveFactory.Create(PrimitiveType.Cylinder, $"Strand{i}", pool, hairMaterial, false);
                strand.transform.localScale = new Vector3(StrandWidth, StrandLength / 2f, StrandWidth);
                strand.enabled = false;
                _strands[i] = strand;
            }
        }

        private void OnToolUsed(ToolUsed used)
        {
            if (_session == null || !isActiveAndEnabled)
            {
                return;
            }

            var zones = _session.Collection.LastTouchedZones;
            var level = _session.Definition.Level;
            for (var i = 0; i < zones.Count; i++)
            {
                if (level.Zones.TryGet(zones[i], out var zone))
                {
                    var center = zone.Center;
                    Launch(new Vector3(center.X, center.Y + RiseMeters, center.Z));
                }
            }
        }

        private void Launch(Vector3 start)
        {
            var slot = 0;
            for (var i = 0; i < PoolSize; i++)
            {
                if (!_active[i])
                {
                    slot = i;
                    break;
                }

                if (_elapsed[i] > _elapsed[slot])
                {
                    slot = i;
                }
            }

            _active[slot] = true;
            _elapsed[slot] = 0f;
            _starts[slot] = start;
            _strands[slot].enabled = true;
            Place(slot, TipPosition());
        }

        private Vector3 TipPosition()
        {
            if (tool != null)
            {
                var tip = tool.ModelTip;
                if (tip != null)
                {
                    return tip.position;
                }
            }

            return transform.position;
        }

        private void Update()
        {
            var end = TipPosition();
            var deltaSeconds = Time.deltaTime;
            for (var i = 0; i < PoolSize; i++)
            {
                if (!_active[i])
                {
                    continue;
                }

                _elapsed[i] += deltaSeconds;
                if (_elapsed[i] >= TravelSeconds)
                {
                    Stop(i);
                }
                else
                {
                    Place(i, end);
                }
            }
        }

        private void Place(int slot, Vector3 end)
        {
            var start = _starts[slot];
            var strand = _strands[slot].transform;
            strand.position = Vector3.Lerp(start, end, _elapsed[slot] / TravelSeconds);
            var direction = end - start;
            if (direction.sqrMagnitude > 1e-6f)
            {
                strand.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            }
        }

        private void Stop(int slot)
        {
            _active[slot] = false;
            _strands[slot].enabled = false;
        }

        private void OnDisable()
        {
            // Strands show only while travelling and none travel while disabled, so enabling again has nothing to restore.
            if (!_built)
            {
                return;
            }

            for (var i = 0; i < PoolSize; i++)
            {
                Stop(i);
            }
        }

        private void OnDestroy() => _toolUsed?.Dispose();
    }
}
