using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Hair
{
    /// <summary>The simulated strands of the piles and drapes near the player (docs/specs/28-hair-at-scale.md rule 3.3): one GPU pool of <see cref="MaxStrands"/> strands, handed out in slabs to the nearest shown piles, simulated by HairStrands.compute and drawn in one procedural draw. Its cost is fixed however many piles the world holds.</summary>
    internal sealed class HairStrandPool
    {
        public const int StrandPoints = 8;
        public const int SlabStrands = 256;
        public const int MaxStrands = 131072;
        public const int MaxPiles = 128;
        public const float StrandMeters = 14f;
        public const float StrandsPerSquareMeter = 3200f;
        public const int MaxStrandsPerPile = 16384;
        private const float LingerSeconds = 3f;
        private const uint NoPile = 0xffffffffu;
        private const int MaxPulls = 4;
        public const int MaxRoots = 32768;
        public const int StrandsPerTuft = 16;
        public const int MaxStrandsPerDrape = 16384;
        private const float DrapeStrandLength = 0.6f;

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
        private static readonly int RootsId = Shader.PropertyToID("_Roots");

        private readonly ComputeShader _compute;
        private readonly Material _material;
        private readonly int _kernel;
        private readonly GraphicsBuffer _strands;
        private readonly GraphicsBuffer _positions;
        private readonly GraphicsBuffer _previous;
        private readonly GraphicsBuffer _piles;
        private readonly GraphicsBuffer _roots;
        private readonly Dictionary<HairDrapeVisual, (int Offset, int Count, int Version)> _rootRanges = new Dictionary<HairDrapeVisual, (int, int, int)>();
        private int _rootCursor;
        private readonly bool[] _slabUsed = new bool[MaxStrands / SlabStrands];
        private readonly bool[] _slotUsed = new bool[MaxPiles];
        private readonly PileSim[] _pileData = new PileSim[MaxPiles];
        private readonly Strand[] _header = new Strand[SlabStrands];
        private readonly Dictionary<Component, Allocation> _allocations = new Dictionary<Component, Allocation>();
        private readonly List<Component> _candidates = new List<Component>();
        private readonly List<Component> _release = new List<Component>();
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
            _roots = new GraphicsBuffer(GraphicsBuffer.Target.Structured, MaxRoots, 32);
            _roots.SetData(new Vector4[MaxRoots * 2]);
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
        public bool Holds(Component owner) => _allocations.ContainsKey(owner);

        /// <summary>Hands strands to the nearest shown piles and drapes within <see cref="StrandMeters"/> that <paramref name="revealed"/> passes, takes them back from the rest, then simulates one step.</summary>
        public void Step(IReadOnlyList<HairPileVisual> piles, IReadOnlyList<HairDrapeVisual> drapes, Vector3 eye, System.Func<string, bool> revealed, IReadOnlyList<HairField.Pull> pulls, float deltaTime, float strandLength, float pluckGrip)
        {
            _candidates.Clear();
            foreach (var pile in piles)
            {
                if (pile.Visible && revealed(pile.Room) && Vector3.Distance(eye, pile.transform.position) - pile.FootprintRadius < StrandMeters)
                {
                    _candidates.Add(pile);
                }
            }

            foreach (var drape in drapes)
            {
                if (drape.IsShown && drape.SheetMesh != null && drape.TuftCount > 0 && revealed(drape.Room) && Mathf.Sqrt(drape.SheetMesh.bounds.SqrDistance(eye)) < StrandMeters)
                {
                    _candidates.Add(drape);
                }
            }

            _candidates.Sort((a, b) => (Center(a) - eye).sqrMagnitude.CompareTo((Center(b) - eye).sqrMagnitude));
            _release.Clear();
            foreach (var pair in _allocations)
            {
                var owner = pair.Key;
                var allocation = pair.Value;
                if (owner == null)
                {
                    _release.Add(owner!);
                    continue;
                }

                if (_candidates.Contains(owner))
                {
                    allocation.LingerUntil = -1f;
                    continue;
                }

                // An owner whose hair just went keeps its strands a moment, so the last of them fly off.
                var shown = Shown(owner);
                if (!shown && allocation.LingerUntil < 0f)
                {
                    allocation.LingerUntil = Time.time + LingerSeconds;
                }

                if (shown || Time.time > allocation.LingerUntil)
                {
                    _release.Add(owner);
                }
            }

            foreach (var owner in _release)
            {
                Release(owner);
            }

            foreach (var owner in _candidates)
            {
                if (!_allocations.ContainsKey(owner))
                {
                    TryAllocate(owner);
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
                _pileData[pair.Value.Slot] = pair.Key is HairPileVisual pile ? PileSim.From(pile) : DrapeSim((HairDrapeVisual)pair.Key);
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
            _compute.SetBuffer(_kernel, RootsId, _roots);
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
            _roots.Release();
        }

        private static Vector3 Center(Component owner) => owner is HairDrapeVisual drape && drape.SheetMesh != null ? drape.SheetMesh.bounds.center : owner.transform.position;

        private static bool Shown(Component owner) => owner is HairPileVisual pile ? pile.Visible : ((HairDrapeVisual)owner).IsShown;

        /// <summary>A drape as the simulation reads it: its tufts' roots, world space, and which still show.</summary>
        private PileSim DrapeSim(HairDrapeVisual drape)
        {
            if (!_rootRanges.TryGetValue(drape, out var range))
            {
                var count = Mathf.Min(drape.TuftCount, MaxRoots - _rootCursor);
                range = (_rootCursor, count, -1);
                _rootCursor += count;
            }

            if (range.Version != drape.ShownVersion && range.Count > 0)
            {
                _roots.SetData(drape.StrandRoots(range.Count), 0, range.Offset * 2, range.Count * 2);
                range.Version = drape.ShownVersion;
            }

            _rootRanges[drape] = range;
            var bounds = drape.SheetMesh!.bounds;
            return new PileSim
            {
                ModelToWorld = Matrix4x4.identity,
                Info = new Vector4(bounds.min.y - 0.1f, bounds.extents.magnitude, drape.Generation, drape.IsShown ? 1f : 0f),
                Roots = new Vector4(1f, range.Offset, range.Count, DrapeStrandLength),
            };
        }

        private static int StrandsFor(Component owner)
        {
            if (owner is HairDrapeVisual drape)
            {
                var strands = Mathf.Clamp(drape.TuftCount * StrandsPerTuft, SlabStrands * 2, MaxStrandsPerDrape);
                return (strands + SlabStrands - 1) / SlabStrands;
            }

            var pile = (HairPileVisual)owner;
            var radius = pile.FootprintRadius;
            var wanted = Mathf.Clamp(Mathf.RoundToInt(Mathf.PI * radius * radius * StrandsPerSquareMeter), SlabStrands * 2, MaxStrandsPerPile);
            return (wanted + SlabStrands - 1) / SlabStrands;
        }

        private void TryAllocate(Component pile)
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

        private void Release(Component pile)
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
            public Vector4 Roots;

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
                    Roots = new Vector4(0f, 0f, 0f, 1f),
                };
            }
        }
    }
}
