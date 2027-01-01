using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>The simulated strands of the piles near the player (docs/specs/28-hair-at-scale.md rule 3.3): one GPU pool of <see cref="MaxStrands"/> strands, handed out in slabs to the nearest shown piles, simulated by HairStrands.compute and drawn in one procedural draw. Its cost is fixed however many piles the world holds.</summary>
    internal sealed class HairStrandPool
    {
        public const int StrandPoints = 8;
        public const int SlabStrands = 256;
        public const int MaxStrands = 98304;
        public const int MaxPiles = 128;
        public const float StrandMeters = 14f;
        public const float StrandsPerSquareMeter = 3200f;
        public const int MaxStrandsPerPile = 16384;
        private const float LingerSeconds = 3f;
        private const uint NoPile = 0xffffffffu;
        private const int MaxPulls = 4;

        private static readonly int StrandsId = Shader.PropertyToID("_Strands");
        private static readonly int PositionsId = Shader.PropertyToID("_Positions");
        private static readonly int PreviousId = Shader.PropertyToID("_Previous");
        private static readonly int PilesId = Shader.PropertyToID("_Piles");
        private static readonly int PullsId = Shader.PropertyToID("_Pulls");
        private static readonly int PullReachId = Shader.PropertyToID("_PullReach");
        private static readonly int PullCountId = Shader.PropertyToID("_PullCount");
        private static readonly int StrandCountId = Shader.PropertyToID("_StrandCount");
        private static readonly int DeltaTimeId = Shader.PropertyToID("_DeltaTime");
        private static readonly int TimeId = Shader.PropertyToID("_Time");
        private static readonly int StrandLengthId = Shader.PropertyToID("_StrandLength");
        private static readonly int PluckGripId = Shader.PropertyToID("_PluckGrip");
        private static readonly int StrandOffsetId = Shader.PropertyToID("_StrandOffset");

        private readonly ComputeShader _compute;
        private readonly Material _material;
        private readonly int _kernel;
        private readonly GraphicsBuffer _strands;
        private readonly GraphicsBuffer _positions;
        private readonly GraphicsBuffer _previous;
        private readonly GraphicsBuffer _piles;
        private readonly bool[] _slabUsed = new bool[MaxStrands / SlabStrands];
        private readonly bool[] _slotUsed = new bool[MaxPiles];
        private readonly PileSim[] _pileData = new PileSim[MaxPiles];
        private readonly Strand[] _header = new Strand[SlabStrands];
        private readonly Dictionary<HairPileVisual, Allocation> _allocations = new Dictionary<HairPileVisual, Allocation>();
        private readonly List<HairPileVisual> _candidates = new List<HairPileVisual>();
        private readonly List<HairPileVisual> _release = new List<HairPileVisual>();
        private readonly Vector4[] _pulls = new Vector4[MaxPulls];
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
        private int _drawStrands;

        private HairStrandPool(ComputeShader compute, Material material)
        {
            _compute = compute;
            _material = material;
            _kernel = compute.FindKernel("Simulate");
            _strands = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxStrands, Marshal.SizeOf<Strand>());
            _positions = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxStrands * StrandPoints, 16);
            _previous = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxStrands * StrandPoints, 16);
            _piles = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxPiles, Marshal.SizeOf<PileSim>());
            var empty = new Strand[MaxStrands];
            for (var i = 0; i < empty.Length; i++)
            {
                empty[i] = new Strand { Pile = NoPile, Generation = NoPile };
            }

            _strands.SetData(empty);
            _positions.SetData(new Vector4[MaxStrands * StrandPoints]);
            _previous.SetData(new Vector4[MaxStrands * StrandPoints]);
            _piles.SetData(_pileData);
        }

        /// <summary>Strands handed to piles right now.</summary>
        public int AllocatedStrands { get; private set; }

        /// <summary>Piles holding strands right now.</summary>
        public int PilesWithStrands => _allocations.Count;

        /// <summary>A pool, or null where the GPU runs no compute shaders or the config names no strand assets: the piles then show their shell fur alone.</summary>
        public static HairStrandPool? Create(HairVisualConfig? config)
        {
            if (config == null || config.StrandCompute == null || config.StrandMaterial == null || !SystemInfo.supportsComputeShaders)
            {
                return null;
            }

            return new HairStrandPool(config.StrandCompute, config.StrandMaterial);
        }

        /// <summary>True while <paramref name="pile"/> holds strands.</summary>
        public bool Holds(HairPileVisual pile) => _allocations.ContainsKey(pile);

        /// <summary>Hands strands to the nearest shown piles within <see cref="StrandMeters"/> that <paramref name="revealed"/> passes, takes them back from the rest, then simulates one step.</summary>
        public void Step(IReadOnlyList<HairPileVisual> piles, Vector3 eye, System.Func<HairPileVisual, bool> revealed, IReadOnlyList<HairField.Pull> pulls, float deltaTime, float strandLength, float pluckGrip)
        {
            _candidates.Clear();
            foreach (var pile in piles)
            {
                if (pile.Visible && revealed(pile) && Vector3.Distance(eye, pile.transform.position) - pile.FootprintRadius < StrandMeters)
                {
                    _candidates.Add(pile);
                }
            }

            _candidates.Sort((a, b) => (a.transform.position - eye).sqrMagnitude.CompareTo((b.transform.position - eye).sqrMagnitude));
            _release.Clear();
            foreach (var pair in _allocations)
            {
                var pile = pair.Key;
                var allocation = pair.Value;
                if (pile == null)
                {
                    _release.Add(pile!);
                    continue;
                }

                if (_candidates.Contains(pile))
                {
                    allocation.LingerUntil = -1f;
                    continue;
                }

                // A pile that just went keeps its strands a moment, so the last of them fly off.
                if (!pile.Visible && allocation.LingerUntil < 0f)
                {
                    allocation.LingerUntil = Time.time + LingerSeconds;
                }

                if (pile.Visible || Time.time > allocation.LingerUntil)
                {
                    _release.Add(pile);
                }
            }

            foreach (var pile in _release)
            {
                Release(pile);
            }

            foreach (var pile in _candidates)
            {
                if (!_allocations.ContainsKey(pile))
                {
                    TryAllocate(pile);
                }
            }

            var highest = -1;
            for (var s = 0; s < _slabUsed.Length; s++)
            {
                if (_slabUsed[s])
                {
                    highest = s;
                }
            }

            _drawStrands = (highest + 1) * SlabStrands;
            AllocatedStrands = 0;
            foreach (var pair in _allocations)
            {
                AllocatedStrands += pair.Value.Slabs.Count * SlabStrands;
                _pileData[pair.Value.Slot] = PileSim.From(pair.Key);
            }

            if (_drawStrands == 0)
            {
                return;
            }

            _piles.SetData(_pileData);
            var count = 0;
            var reach = Vector4.zero;
            foreach (var pull in pulls)
            {
                if (count == MaxPulls)
                {
                    break;
                }

                _pulls[count] = new Vector4(pull.Point.x, pull.Point.y, pull.Point.z, pull.Strength);
                reach[count] = pull.Reach;
                count++;
            }

            _compute.SetBuffer(_kernel, StrandsId, _strands);
            _compute.SetBuffer(_kernel, PositionsId, _positions);
            _compute.SetBuffer(_kernel, PreviousId, _previous);
            _compute.SetBuffer(_kernel, PilesId, _piles);
            _compute.SetVectorArray(PullsId, _pulls);
            _compute.SetVector(PullReachId, reach);
            _compute.SetInt(PullCountId, count);
            _compute.SetInt(StrandCountId, _drawStrands);
            _compute.SetFloat(DeltaTimeId, deltaTime);
            _compute.SetFloat(TimeId, Time.time);
            _compute.SetFloat(StrandLengthId, strandLength);
            _compute.SetFloat(PluckGripId, pluckGrip);
            _compute.Dispatch(_kernel, (_drawStrands + 63) / 64, 1, 1);
        }

        /// <summary>Draws every strand for <paramref name="camera"/> in one procedural draw.</summary>
        public int Draw(Camera camera, int layer)
        {
            if (_drawStrands == 0)
            {
                return 0;
            }

            _block.SetBuffer(StrandsId, _strands);
            _block.SetBuffer(PositionsId, _positions);
            _block.SetInt(StrandOffsetId, 0);
            var rp = new RenderParams(_material)
            {
                worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
                matProps = _block,
                layer = layer,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = true,
                camera = camera,
            };
            Graphics.RenderPrimitives(rp, MeshTopology.Triangles, _drawStrands * (StrandPoints - 1) * 6, 1);
            return 1;
        }

        /// <summary>Reads the strands back from the GPU and counts them: held in a pile, flying free, gone. Slow; for tests.</summary>
        public (int Attached, int Free, int Gone) Count()
        {
            if (_drawStrands == 0)
            {
                return (0, 0, 0);
            }

            var states = new Strand[_drawStrands];
            _strands.GetData(states);
            int attached = 0, free = 0, gone = 0;
            foreach (var strand in states)
            {
                if (strand.Pile == NoPile || strand.Generation == NoPile)
                {
                    continue;
                }

                switch (strand.State)
                {
                    case 0u:
                        attached++;
                        break;
                    case 1u:
                        free++;
                        break;
                    case 2u:
                        gone++;
                        break;
                }
            }

            return (attached, free, gone);
        }

        public void Dispose()
        {
            _strands.Release();
            _positions.Release();
            _previous.Release();
            _piles.Release();
        }

        private static int StrandsFor(HairPileVisual pile)
        {
            var radius = pile.FootprintRadius;
            var wanted = Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * radius * radius * StrandsPerSquareMeter), SlabStrands * 2, MaxStrandsPerPile);
            return (wanted + SlabStrands - 1) / SlabStrands;
        }

        private void TryAllocate(HairPileVisual pile)
        {
            var slot = System.Array.IndexOf(_slotUsed, false);
            if (slot < 0)
            {
                return;
            }

            var need = StrandsFor(pile);
            var slabs = new List<int>();
            for (var s = 0; s < _slabUsed.Length && slabs.Count < need; s++)
            {
                if (!_slabUsed[s])
                {
                    slabs.Add(s);
                }
            }

            if (slabs.Count == 0)
            {
                return;
            }

            _slotUsed[slot] = true;
            foreach (var s in slabs)
            {
                _slabUsed[s] = true;
                WriteHeaders(s, (uint)slot);
            }

            _allocations[pile] = new Allocation(slot, slabs);
        }

        private void Release(HairPileVisual pile)
        {
            if (!_allocations.TryGetValue(pile, out var allocation))
            {
                return;
            }

            foreach (var s in allocation.Slabs)
            {
                _slabUsed[s] = false;
                WriteHeaders(s, NoPile);
            }

            _slotUsed[allocation.Slot] = false;
            _pileData[allocation.Slot] = default;
            _allocations.Remove(pile);
        }

        /// <summary>Points slab <paramref name="slab"/>'s strands at pile slot <paramref name="slot"/>; a generation no pile has makes them grow back in place on the next step.</summary>
        private void WriteHeaders(int slab, uint slot)
        {
            for (var i = 0; i < _header.Length; i++)
            {
                _header[i] = new Strand { Pile = slot, State = 3u, Generation = NoPile, Timer = 0f };
            }

            _strands.SetData(_header, 0, slab * SlabStrands, SlabStrands);
        }

        private sealed class Allocation
        {
            public Allocation(int slot, List<int> slabs)
            {
                Slot = slot;
                Slabs = slabs;
            }

            public int Slot { get; }

            public List<int> Slabs { get; }

            public float LingerUntil { get; set; } = -1f;
        }

        /// <summary>One strand's header, laid out as HairStrands.compute reads it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct Strand
        {
            public uint Pile;
            public uint State;
            public uint Generation;
            public float Timer;
        }

        /// <summary>One pile as the simulation reads it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        private struct PileSim
        {
            public Matrix4x4 ModelToWorld;
            public Vector4 Heap;
            public Vector4 Bite0;
            public Vector4 Bite1;
            public Vector4 Bite2;
            public Vector4 Bite3;
            public Vector4 Depths;
            public Vector4 Info;

            public static PileSim From(HairPileVisual pile)
            {
                var instance = pile.Instance(pile.ModelMatrix(Matrix4x4.identity), Matrix4x4.identity, 0f, 0);
                return new PileSim
                {
                    ModelToWorld = instance.ObjectToWorld,
                    Heap = instance.Heap,
                    Bite0 = instance.Bite0,
                    Bite1 = instance.Bite1,
                    Bite2 = instance.Bite2,
                    Bite3 = instance.Bite3,
                    Depths = instance.Depths,
                    Info = new Vector4(pile.transform.position.y, pile.FootprintRadius, pile.Generation, pile.Visible ? 1f : 0f),
                };
            }
        }
    }
}
