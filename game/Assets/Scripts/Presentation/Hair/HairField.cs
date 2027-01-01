using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Golden.Presentation.Hair
{
    /// <summary>Draws every hair pile of a scene (docs/specs/28-hair-at-scale.md section 3): piles hold no renderers, so a scene of any size costs the same few draws. Each frame it draws the piles of the rooms the player can see into, culled to the camera, as heaps of shell fur at the detail their distance gives them; hands simulated strands to the nearest piles; carves bites where hair is taken, plucking the strands there; and leans fur and strands toward the tool pulling them.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    [DefaultExecutionOrder(1000)]
    public sealed class HairField : MonoBehaviour
    {
        public const float NearMeters = 10f;
        public const float MidMeters = 26f;
        public const float FarMeters = 80f;
        public const int NearShells = 16;
        public const int MidShells = 8;
        public const int FarShells = 4;
        public const int MaxBites = 4;
        public const int MaxChunks = 900;

        private const string RootName = "HairField";
        private const float BiteRadius = 0.5f;
        private const float BiteReach = 0.62f;
        private const float BiteDepthPerFraction = 2.4f;
        private const float BoundsPadding = 1.35f;
        private const float ChunkKillMeters = 0.12f;

        /// <summary>A body disc's rings and segments at each detail level: the heap lifts it in the shader.</summary>
        private static readonly (int Rings, int Segments)[] BodyDetail = { (28, 84), (14, 42), (7, 20) };
        private HashSet<string>? _revealed;
        private readonly Mesh?[] _bodies = new Mesh?[3];
        private HairStrandPool? _strands;
        private bool _strandsTried;

        private static readonly int InstancesId = Shader.PropertyToID("_HairInstances");
        private static readonly int SuctionId = Shader.PropertyToID("_HairSuction");
        private static readonly int SuctionShapeId = Shader.PropertyToID("_HairSuctionShape");
        private static readonly Dictionary<Scene, HairField> Fields = new Dictionary<Scene, HairField>();
        private static readonly List<Pull> Pulls = new List<Pull>();

        /// <summary>Last frame's pulls: anything reading pulls in its Update may run before this frame's tools report, so both frames count.</summary>
        private static readonly List<Pull> LastPulls = new List<Pull>();

        private readonly List<HairPileVisual> _piles = new List<HairPileVisual>();
        private readonly List<HairDrapeVisual> _sheets = new List<HairDrapeVisual>();
        private readonly List<Batch> _batches = new List<Batch>();
        private readonly Plane[] _planes = new Plane[6];
        private ParticleSystem? _chunks;
        private ParticleSystem.Particle[] _chunkBuffer = new ParticleSystem.Particle[MaxChunks];
        private Mesh? _chunkMesh;

        /// <summary>Piles registered with the field.</summary>
        public int Registered => _piles.Count;

        /// <summary>Piles drawn last frame, after culling.</summary>
        public int DrawnPiles { get; private set; }

        /// <summary>Indirect draws issued last frame, shells included, shadows not counted.</summary>
        public int DrawCalls { get; private set; }

        /// <summary>Piles holding simulated strands.</summary>
        public int PilesWithStrands => _strands?.PilesWithStrands ?? 0;

        /// <summary>True when the GPU simulates strands here.</summary>
        public bool SimulatesStrands => _strands != null;

        /// <summary>True while <paramref name="owner"/>, a pile or a drape, holds simulated strands.</summary>
        internal bool HoldsStrands(Component owner) => _strands != null && _strands.Holds(owner);

        /// <summary>Reads the strands back and counts them: held, flying free, gone. Slow; for tests.</summary>
        public (int Attached, int Free, int Gone) StrandCounts() => _strands?.Count() ?? (0, 0, 0);

        /// <summary>Sets the rooms whose hair draws (docs/specs/28-hair-at-scale.md rule 3.1.4): the player's and those open to it. Null draws every room.</summary>
        public void SetRevealedRooms(IEnumerable<string>? rooms)
        {
            if (rooms == null)
            {
                _revealed = null;
                return;
            }

            _revealed ??= new HashSet<string>();
            _revealed.Clear();
            _revealed.UnionWith(rooms);
        }

        /// <summary>True when the room <paramref name="room"/>'s hair draws.</summary>
        public bool IsRevealed(string room) => _revealed == null || room.Length == 0 || _revealed.Contains(room);

        /// <summary>Fur chunks in flight.</summary>
        public int ChunkCount => _chunks != null ? _chunks.particleCount : 0;

        /// <summary>The strongest pull this frame, or none.</summary>
        public static bool TryStrongest(out Vector3 point, out float strength, out float reach)
        {
            point = Vector3.zero;
            strength = 0f;
            reach = 0f;
            foreach (var pull in Pulls)
            {
                if (pull.Strength > strength)
                {
                    point = pull.Point;
                    strength = pull.Strength;
                    reach = pull.Reach;
                }
            }

            return strength > 0f;
        }

        /// <summary>Reports a point pulling hair this frame (docs/specs/28-hair-at-scale.md rule 3.3): a tool's mouth while it collects, a click's tip, an active black hole. Fur leans toward the strongest, and hair taken this frame leaves toward the nearest.</summary>
        public static void AddPull(Vector3 point, float strength, float reach)
        {
            Pulls.Add(new Pull(point, Mathf.Clamp01(strength), reach));
        }

        /// <summary>The field of <paramref name="owner"/>'s scene if it has one; never creates one, so teardown can call it while a scene unloads.</summary>
        internal static bool TryFor(GameObject owner, out HairField field) => Fields.TryGetValue(owner.scene, out field!) && field != null;

        /// <summary>The field of <paramref name="owner"/>'s scene, created on first use.</summary>
        public static HairField For(GameObject owner)
        {
            var scene = owner.scene;
            if (Fields.TryGetValue(scene, out var field) && field != null)
            {
                return field;
            }

            var go = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(go, scene);
            field = go.AddComponent<HairField>();
            Fields[scene] = field;
            return field;
        }

        internal void Register(HairPileVisual pile)
        {
            if (!_piles.Contains(pile))
            {
                _piles.Add(pile);
            }
        }

        internal void RegisterSheet(HairDrapeVisual sheet)
        {
            if (sheet.SheetMesh != null && !_sheets.Contains(sheet))
            {
                _sheets.Add(sheet);
            }
        }

        internal void UnregisterSheet(HairDrapeVisual sheet) => _sheets.Remove(sheet);

        internal void Unregister(HairPileVisual pile)
        {
            _piles.Remove(pile);
        }

        /// <summary>The nearest pull to <paramref name="point"/> this frame, or false.</summary>
        internal static bool TryNearest(Vector3 point, out Pull nearest)
        {
            nearest = default;
            var best = float.MaxValue;
            foreach (var pull in Pulls.Count > 0 ? Pulls : LastPulls)
            {
                var d = (pull.Point - point).sqrMagnitude;
                if (d < best && d < pull.Reach * pull.Reach * 4f)
                {
                    best = d;
                    nearest = pull;
                }
            }

            return best < float.MaxValue;
        }

        private void LateUpdate()
        {
            var hasPull = TryStrongest(out var pullPoint, out var pullStrength, out var pullReach);
            Shader.SetGlobalVector(SuctionId, hasPull ? new Vector4(pullPoint.x, pullPoint.y, pullPoint.z, pullStrength) : Vector4.zero);
            Shader.SetGlobalVector(SuctionShapeId, new Vector4(Mathf.Max(0.5f, pullReach * 0.6f), 0.22f, 0.006f, 0f));
            foreach (var pile in _piles)
            {
                Carve(pile);
            }

            SteerChunks(Time.deltaTime);
            StepStrands();
            LastPulls.Clear();
            LastPulls.AddRange(Pulls);
            Pulls.Clear();
        }

        private void StepStrands()
        {
            var config = _piles.Count > 0 ? _piles[0].Config : _sheets.Count > 0 ? _sheets[0].Config : null;
            if (!_strandsTried && config != null)
            {
                _strandsTried = true;
                _strands = HairStrandPool.Create(config);
            }

            var camera = Camera.main;
            if (_strands == null || camera == null || config == null)
            {
                return;
            }

            _strands.Step(_piles, _sheets, camera.transform.position, IsRevealed, Pulls.Count > 0 ? Pulls : LastPulls, Time.deltaTime, config.StrandLength, config.PluckGrip);
        }

        private void OnEnable() => RenderPipelineManager.beginCameraRendering += OnBeginCamera;

        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= OnBeginCamera;

        /// <summary>Each camera draws the piles it sees at the detail its distance gives them.</summary>
        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType == CameraType.Game || camera.cameraType == CameraType.SceneView)
            {
                Draw(camera);
            }
        }

        /// <summary>Carves a bite on the side facing whatever took hair from the pile this frame, and tears chunks off there.</summary>
        private void Carve(HairPileVisual pile)
        {
            var taken = pile.TakeRemoved();
            if (taken <= 0f || !pile.Visible)
            {
                return;
            }

            var center = pile.transform.position;
            Vector3 toward;
            var pulled = TryNearest(center, out var pull);
            if (pulled)
            {
                toward = pull.Point;
            }
            else
            {
                var camera = Camera.main;
                toward = camera != null ? camera.transform.position : center + Vector3.forward;
            }

            var local = pile.ModelSpace(toward);
            var flat = new Vector2(local.x, local.z);
            flat = flat.sqrMagnitude > 1e-6f ? flat.normalized : Vector2.up;
            var bite = new Vector3(flat.x * BiteReach, 0.35f, flat.y * BiteReach);
            pile.AddBite(bite, BiteRadius, taken * BiteDepthPerFraction);
            // Near piles shed their own strands; far ones, without strands, tear off chunks.
            if (_strands == null || !_strands.Holds(pile))
            {
                EmitChunks(pile, bite, taken, pulled ? pull : (Pull?)null);
            }
        }

        private void EmitChunks(HairPileVisual pile, Vector3 biteModel, float taken, Pull? pull)
        {
            if (pile.Config == null)
            {
                return;
            }

            var hair = taken * pile.InitialHair;
            var count = Mathf.Clamp(Mathf.RoundToInt(hair * 0.35f), 1, 14);
            EmitAt(pile.WorldFromModel(biteModel), Mathf.Clamp(pile.FootprintRadius * 0.11f, 0.04f, 0.14f), count, pile.Config, pull, pile.FootprintRadius * 0.18f);
        }

        /// <summary>Tears <paramref name="count"/> fur chunks off at <paramref name="origin"/>: toward the pull when there is one, up and tumbling when not.</summary>
        internal void EmitAt(Vector3 origin, float size, int count, HairVisualConfig config, Pull? pull, float spread = 0.05f)
        {
            var chunks = EnsureChunks(config);
            if (chunks == null)
            {
                return;
            }

            for (var i = 0; i < count; i++)
            {
                var start = origin + (Random.insideUnitSphere * spread);
                Vector3 velocity;
                if (pull != null && pull.Value.Strength > 0.2f)
                {
                    var to = (pull.Value.Point - start).normalized;
                    velocity = (to * Random.Range(1.2f, 2.6f)) + (Vector3.up * Random.Range(0.4f, 1.2f)) + (Random.insideUnitSphere * 0.6f);
                }
                else
                {
                    velocity = (Vector3.up * Random.Range(1.2f, 2.4f)) + (Random.insideUnitSphere * 0.9f);
                }

                var emit = new ParticleSystem.EmitParams
                {
                    position = start,
                    velocity = velocity,
                    startSize = size * Random.Range(0.6f, 1.3f),
                    rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f)),
                    angularVelocity3D = Random.onUnitSphere * Random.Range(180f, 720f),
                    startLifetime = Random.Range(0.9f, 1.6f),
                    startColor = Color.Lerp(new Color(0.85f, 0.6f, 0.28f), new Color(1f, 0.84f, 0.5f), Random.value),
                };
                chunks.Emit(emit, 1);
            }
        }

        /// <summary>Chunks fly into the nearest pull, faster as they close, shrinking into its mouth; without one they pop up, tumble and fall.</summary>
        private void SteerChunks(float deltaSeconds)
        {
            if (_chunks == null || _chunks.particleCount == 0)
            {
                return;
            }

            if (_chunkBuffer.Length < _chunks.main.maxParticles)
            {
                _chunkBuffer = new ParticleSystem.Particle[_chunks.main.maxParticles];
            }

            var count = _chunks.GetParticles(_chunkBuffer);
            for (var i = 0; i < count; i++)
            {
                var particle = _chunkBuffer[i];
                if (TryNearest(particle.position, out var pull) && pull.Strength > 0.2f)
                {
                    var to = pull.Point - particle.position;
                    var distance = to.magnitude;
                    if (distance < ChunkKillMeters)
                    {
                        particle.remainingLifetime = 0f;
                    }
                    else
                    {
                        var accel = (to / distance) * (30f * pull.Strength / (0.4f + distance));
                        particle.velocity = (particle.velocity + (accel * deltaSeconds)) * (1f - (2.5f * deltaSeconds));
                        particle.startSize *= distance < 0.6f ? 1f - (3f * deltaSeconds) : 1f;
                    }
                }

                _chunkBuffer[i] = particle;
            }

            _chunks.SetParticles(_chunkBuffer, count);
        }

        private ParticleSystem? EnsureChunks(HairVisualConfig config)
        {
            if (_chunks != null)
            {
                return _chunks;
            }

            var material = config.ChunkMaterial;
            if (material == null)
            {
                return null;
            }

            var go = new GameObject("HairChunks") { layer = gameObject.layer };
            go.transform.SetParent(transform, false);
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = MaxChunks;
            main.startSpeed = 0f;
            main.startRotation3D = true;
            main.gravityModifier = 0.9f;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var drag = system.limitVelocityOverLifetime;
            drag.enabled = true;
            drag.limit = 9f;
            drag.dampen = 0.08f;
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.2f));
            var collision = system.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision3D;
            collision.quality = ParticleSystemCollisionQuality.Low;
            collision.bounce = 0.15f;
            collision.dampen = 0.6f;
            collision.lifetimeLoss = 0.2f;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            _chunkMesh = ChunkMesh();
            renderer.mesh = _chunkMesh;
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            system.Play();
            _chunks = system;
            return system;
        }

        /// <summary>A torn-off clump: three crossed wisp cards 1 m across.</summary>
        private static Mesh ChunkMesh()
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            var axes = new[] { Quaternion.identity, Quaternion.Euler(0f, 60f, 35f), Quaternion.Euler(0f, 120f, -35f) };
            foreach (var turn in axes)
            {
                var start = vertices.Count;
                vertices.Add(turn * new Vector3(-0.5f, -0.5f, 0f));
                vertices.Add(turn * new Vector3(0.5f, -0.5f, 0f));
                vertices.Add(turn * new Vector3(0.5f, 0.5f, 0f));
                vertices.Add(turn * new Vector3(-0.5f, 0.5f, 0f));
                uvs.Add(new Vector2(0f, 0f));
                uvs.Add(new Vector2(1f, 0f));
                uvs.Add(new Vector2(1f, 1f));
                uvs.Add(new Vector2(0f, 1f));
                triangles.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            var mesh = new Mesh { name = "HairChunk" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Draw(Camera camera)
        {
            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            foreach (var batch in _batches)
            {
                batch.Clear();
            }

            var eye = camera.transform.position;
            var drawn = 0;
            HairVisualConfig? pileConfig = null;
            foreach (var pile in _piles)
            {
                if (!pile.Visible || pile.Config?.ShellMaterial == null || !IsRevealed(pile.Room))
                {
                    continue;
                }

                var center = pile.transform.position;
                var radius = pile.FootprintRadius * BoundsPadding;
                var distance = Vector3.Distance(eye, center);
                if (distance - radius > FarMeters || !GeometryUtility.TestPlanesAABB(_planes, new Bounds(center + (Vector3.up * radius * 0.4f), Vector3.one * (radius * 2f))))
                {
                    continue;
                }

                drawn++;
                pileConfig ??= pile.Config;
                var level = distance < NearMeters ? 0 : distance < MidMeters ? 1 : 2;
                var shells = level == 0 ? NearShells : level == 1 ? MidShells : FarShells;
                var matrix = pile.ModelMatrix(Matrix4x4.identity);
                var inverse = matrix.inverse;
                var body = _bodies[level] ??= BodyMesh(BodyDetail[level].Rings, BodyDetail[level].Segments);
                var batch = BatchFor(body, new[] { pile.Config.ShellMaterial }, true, level, false, null);
                for (var k = 0; k < shells; k++)
                {
                    batch.Add(pile.Instance(matrix, inverse, k / (float)(shells - 1), shells));
                }
            }

            // Drapes: shell fur on each settled cloth sheet, thinning with the drape's hair.
            pileConfig ??= _piles.Count > 0 ? _piles[0].Config : _sheets.Count > 0 ? _sheets[0].Config : null;
            foreach (var sheet in _sheets)
            {
                if (!sheet.IsShown || sheet.SheetMesh == null || pileConfig == null || pileConfig.ShellMaterial == null || !IsRevealed(sheet.Room))
                {
                    continue;
                }

                var bounds = sheet.SheetMesh.bounds;
                var distance = Mathf.Sqrt(bounds.SqrDistance(eye));
                if (distance > FarMeters || !GeometryUtility.TestPlanesAABB(_planes, bounds))
                {
                    continue;
                }

                var level = distance < NearMeters ? 0 : distance < MidMeters ? 1 : 2;
                var shells = level == 0 ? 12 : level == 1 ? 6 : 3;
                var batch = BatchFor(sheet.SheetMesh, new[] { pileConfig.ShellMaterial }, true, level, false, null);
                for (var k = 0; k < shells; k++)
                {
                    batch.Add(sheet.SheetInstance(k / (float)(shells - 1), shells));
                }
            }

            DrawnPiles = drawn;
            var calls = 0;
            foreach (var batch in _batches)
            {
                calls += batch.Draw(gameObject.layer, InstancesId, camera);
            }

            calls += _strands?.Draw(camera, gameObject.layer) ?? 0;

            DrawCalls = calls;
        }

        /// <summary>A pile's body: a flat disc of unit radius, rings close at the rim where the heap's edge wanders, that the shell shader lifts into the pile's heap.</summary>
        private static Mesh BodyMesh(int rings, int segments)
        {
            var vertices = new List<Vector3> { Vector3.zero };
            var triangles = new List<int>();
            for (var r = 1; r <= rings; r++)
            {
                var radius = Mathf.Pow(r / (float)rings, 0.8f);
                for (var sgm = 0; sgm < segments; sgm++)
                {
                    var a = sgm * Mathf.PI * 2f / segments;
                    vertices.Add(new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
                }
            }

            for (var sgm = 0; sgm < segments; sgm++)
            {
                triangles.AddRange(new[] { 0, 1 + ((sgm + 1) % segments), 1 + sgm });
            }

            for (var r = 1; r < rings; r++)
            {
                var inner = 1 + ((r - 1) * segments);
                var outer = 1 + (r * segments);
                for (var sgm = 0; sgm < segments; sgm++)
                {
                    var next = (sgm + 1) % segments;
                    triangles.AddRange(new[] { inner + sgm, inner + next, outer + sgm, inner + next, outer + next, outer + sgm });
                }
            }

            var mesh = new Mesh { name = "HairHeapBody" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            var normals = new Vector3[vertices.Count];
            var colors = new Color[vertices.Count];
            for (var i = 0; i < normals.Length; i++)
            {
                normals[i] = Vector3.up;
                colors[i] = Color.white;
            }

            mesh.normals = normals;
            mesh.colors = colors;
            mesh.bounds = new Bounds(Vector3.up, Vector3.one * 4f);
            return mesh;
        }

        private Batch BatchFor(Mesh mesh, Material[] materials, bool shell, int level, bool shadows, GameObject? model)
        {
            foreach (var batch in _batches)
            {
                if (batch.Mesh == mesh && batch.Shell == shell && batch.Level == level)
                {
                    return batch;
                }
            }

            var created = new Batch(model, shell, level, mesh, materials, shadows);
            _batches.Add(created);
            return created;
        }

        private void OnDestroy()
        {
            foreach (var batch in _batches)
            {
                batch.Dispose();
            }

            _batches.Clear();
            _strands?.Dispose();
            _strands = null;
            foreach (var body in _bodies)
            {
                if (body != null)
                {
                    Destroy(body);
                }
            }

            if (_chunkMesh != null)
            {
                Destroy(_chunkMesh);
            }

            Fields.Remove(gameObject.scene);
        }

        /// <summary>A point pulling hair this frame.</summary>
        internal readonly struct Pull
        {
            public Pull(Vector3 point, float strength, float reach)
            {
                Point = point;
                Strength = strength;
                Reach = reach;
            }

            public Vector3 Point { get; }

            public float Strength { get; }

            public float Reach { get; }
        }

        /// <summary>One pile or shell instance, laid out as HairField.hlsl reads it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct Instance
        {
            public Matrix4x4 ObjectToWorld;
            public Matrix4x4 WorldToObject;
            public Vector4 Data;
            public Vector4 Bite0;
            public Vector4 Bite1;
            public Vector4 Bite2;
            public Vector4 Bite3;
            public Vector4 Depths;
            public Vector4 Heap;
        }

        /// <summary>The instances of one model at one detail level, drawn as one indirect draw per submesh.</summary>
        private sealed class Batch
        {
            private readonly Mesh _mesh;
            private readonly Material[] _materials;
            private readonly bool _shadows;
            private readonly List<Instance> _instances = new List<Instance>();
            private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();
            private GraphicsBuffer? _buffer;
            private GraphicsBuffer? _args;

            public Batch(GameObject? model, bool shell, int level, Mesh mesh, Material[] materials, bool shadows)
            {
                Model = model;
                Shell = shell;
                Level = level;
                _mesh = mesh;
                _materials = materials;
                _shadows = shadows;
            }

            public GameObject? Model { get; }

            public Mesh Mesh => _mesh;

            public bool Shell { get; }

            public int Level { get; }

            public int LastCount { get; private set; }

            public void Clear() => _instances.Clear();

            public void Add(Instance instance) => _instances.Add(instance);

            public int Draw(int layer, int instancesId, Camera camera)
            {
                LastCount = _instances.Count;
                if (_instances.Count == 0)
                {
                    return 0;
                }

                var stride = Marshal.SizeOf<Instance>();
                if (_buffer == null || _buffer.count < _instances.Count)
                {
                    _buffer?.Release();
                    _buffer = new GraphicsBuffer(GraphicsBuffer.Target.Structured, Mathf.NextPowerOfTwo(Mathf.Max(16, _instances.Count)), stride);
                }

                _buffer.SetData(_instances);
                var submeshes = Mathf.Min(_mesh.subMeshCount, _materials.Length);
                if (_args == null || _args.count < submeshes)
                {
                    _args?.Release();
                    _args = new GraphicsBuffer(GraphicsBuffer.Target.IndirectArguments, Mathf.Max(1, submeshes), GraphicsBuffer.IndirectDrawIndexedArgs.size);
                }

                var commands = new GraphicsBuffer.IndirectDrawIndexedArgs[submeshes];
                for (var s = 0; s < submeshes; s++)
                {
                    commands[s].indexCountPerInstance = _mesh.GetIndexCount(s);
                    commands[s].instanceCount = (uint)_instances.Count;
                    commands[s].startIndex = _mesh.GetIndexStart(s);
                    commands[s].baseVertexIndex = _mesh.GetBaseVertex(s);
                    commands[s].startInstance = 0;
                }

                _args.SetData(commands);
                _block.SetBuffer(instancesId, _buffer);
                var draws = 0;
                for (var s = 0; s < submeshes; s++)
                {
                    if (_materials[s] == null)
                    {
                        continue;
                    }

                    var rp = new RenderParams(_materials[s])
                    {
                        worldBounds = new Bounds(Vector3.zero, Vector3.one * 100000f),
                        matProps = _block,
                        layer = layer,
                        shadowCastingMode = _shadows ? ShadowCastingMode.On : ShadowCastingMode.Off,
                        receiveShadows = true,
                        camera = camera,
                    };
                    Graphics.RenderMeshIndirect(rp, _mesh, _args, 1, s);
                    draws++;
                }

                return draws;
            }

            public void Dispose()
            {
                _buffer?.Release();
                _args?.Release();
                _buffer = null;
                _args = null;
            }
        }
    }
}
