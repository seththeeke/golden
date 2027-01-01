using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Core.Util;
using Golden.Presentation.Hair;
using UnityEngine;
using UnityEngine.Rendering;

namespace Golden.Presentation.Boss
{
    /// <summary>
    /// Draws every boss pile with the hair pile placeholder, scaled by its remaining fraction (docs/specs/27-final-boss.md section 6):
    /// a clump or a mound shrinks as it is cleaned, and a hole is a dark ring with hair welling up toward its overflow.
    /// </summary>
    /// <remarks>Follows <see cref="BossHair.Piles"/> each frame, so it never misses an added or removed pile.</remarks>
    public sealed class BossPileView : MonoBehaviour, IGameRootConsumer
    {
        private const float RingHeight = 0.02f;
        private const float RingMargin = 1.15f;
        private const long FullTurnDegrees = 360;

        [SerializeField] private HairVisualConfig? config;
        [SerializeField] private Material? holeMaterial;

        private readonly Dictionary<ZoneId, PileVisual> _visuals = new Dictionary<ZoneId, PileVisual>();
        private readonly List<ZoneId> _gone = new List<ZoneId>();
        private GameSession? _session;
        private int _frame;

        /// <summary>The number of piles drawn.</summary>
        public int Count => _visuals.Count;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Clear();
            _session = session;
            Follow(0f, true);
        }

        /// <summary>The fraction of its full size <paramref name="pile"/> is drawn at, or 0 when it is not drawn.</summary>
        public float DisplayedFraction(ZoneId pile) => _visuals.TryGetValue(pile, out var visual) ? visual.Displayed : 0f;

        /// <summary>True when <paramref name="pile"/> is drawn with a hole's dark ring.</summary>
        public bool HasRing(ZoneId pile) => _visuals.TryGetValue(pile, out var visual) && visual.Ring != null;

        /// <summary>Sets the serialized fields; for tests and the builders.</summary>
        internal void Configure(HairVisualConfig? visuals, Material? hole)
        {
            config = visuals;
            holeMaterial = hole;
        }

        private void Update() => Follow(Time.deltaTime, false);

        private void Follow(float deltaSeconds, bool snap)
        {
            if (_session == null)
            {
                return;
            }

            _frame++;
            var piles = _session.BossHair.Piles;
            for (var i = 0; i < piles.Count; i++)
            {
                var pile = piles[i];
                var fresh = snap;
                if (!_visuals.TryGetValue(pile.Id, out var visual))
                {
                    visual = Create(pile);
                    _visuals.Add(pile.Id, visual);
                    fresh = true;
                }

                visual.Seen = _frame;
                var actual = Target(pile);
                visual.Displayed = fresh || config == null ? actual : HairEase.Step(visual.Displayed, actual, config.EaseRate, deltaSeconds);
                Apply(visual, pile.RemainingHair);
            }

            _gone.Clear();
            foreach (var pair in _visuals)
            {
                if (pair.Value.Seen != _frame)
                {
                    _gone.Add(pair.Key);
                }
            }

            foreach (var id in _gone)
            {
                Destroy(_visuals[id].Root.gameObject);
                _visuals.Remove(id);
            }
        }

        /// <summary>A clump or mound draws its remaining fraction; a hole draws its hair over the hair at which it overflows.</summary>
        private float Target(BossPile pile)
        {
            if (pile.Kind != BossPileKind.HOLE)
            {
                return pile.InitialHair > 0 ? Mathf.Clamp01((float)(pile.RemainingHair / pile.InitialHair)) : 0f;
            }

            var overflow = _session!.Definition.Level.Boss?.Dig.OverflowHair ?? pile.InitialHair;
            return overflow > 0 ? Mathf.Clamp01((float)(pile.RemainingHair / overflow)) : 0f;
        }

        private PileVisual Create(BossPile pile)
        {
            var root = PrimitiveFactory.Empty(pile.Id.Value, transform, Vector3.zero);
            root.position = new Vector3(pile.Center.X, pile.Center.Y, pile.Center.Z);
            var radius = (float)pile.RadiusMeters;
            MeshRenderer? ring = null;
            if (pile.Kind == BossPileKind.HOLE)
            {
                ring = PrimitiveFactory.Create(PrimitiveType.Cylinder, "Ring", root, holeMaterial, false);
                ring.transform.localPosition = new Vector3(0f, RingHeight / 2f, 0f);
                ring.transform.localScale = new Vector3(2f * radius * RingMargin, RingHeight / 2f, 2f * radius * RingMargin);
            }

            var yaw = (float)(StableHash.Fnv1a32(pile.Id.Value) % FullTurnDegrees);
            return new PileVisual(root, ring, radius, yaw);
        }

        /// <summary>Shows the model that holds <paramref name="hair"/>, scaled to the pile's radius times the square root of the displayed fraction.</summary>
        private void Apply(PileVisual visual, double hair)
        {
            if (config == null)
            {
                return;
            }

            var index = ModelFor(config, (float)hair);
            if (index != visual.ModelIndex)
            {
                if (visual.Model != null)
                {
                    Destroy(visual.Model.gameObject);
                    visual.Model = null;
                }

                visual.ModelIndex = index;
                var prefab = index >= 0 ? config.PileModels[index].Model : null;
                if (prefab != null)
                {
                    var instance = Instantiate(prefab, visual.Root, false);
                    instance.name = prefab.name;
                    instance.transform.localRotation = Quaternion.Euler(0f, visual.Yaw, 0f);
                    foreach (var child in instance.GetComponentsInChildren<Transform>(true))
                    {
                        child.gameObject.layer = gameObject.layer;
                    }

                    foreach (var renderer in instance.GetComponentsInChildren<Renderer>(true))
                    {
                        renderer.shadowCastingMode = ShadowCastingMode.On;
                    }

                    visual.Model = instance.transform;
                }
            }

            if (visual.Model != null)
            {
                var shown = visual.Displayed >= HairEase.HiddenBelow;
                visual.Model.gameObject.SetActive(shown);
                visual.Model.localScale = Vector3.one * (visual.Radius * Mathf.Sqrt(Mathf.Max(0f, visual.Displayed)));
            }
        }

        private static int ModelFor(HairVisualConfig visuals, float hair)
        {
            var models = visuals.PileModels;
            for (var i = 0; i < models.Count; i++)
            {
                if (hair <= models[i].MaxHair)
                {
                    return i;
                }
            }

            return models.Count - 1;
        }

        private void Clear()
        {
            foreach (var visual in _visuals.Values)
            {
                if (visual.Root != null)
                {
                    Destroy(visual.Root.gameObject);
                }
            }

            _visuals.Clear();
        }

        private void OnDestroy() => Clear();

        /// <summary>One pile's drawn objects.</summary>
        private sealed class PileVisual
        {
            public PileVisual(Transform root, MeshRenderer? ring, float radius, float yaw)
            {
                Root = root;
                Ring = ring;
                Radius = radius;
                Yaw = yaw;
            }

            public Transform Root { get; }

            public MeshRenderer? Ring { get; }

            public float Radius { get; }

            public float Yaw { get; }

            public Transform? Model { get; set; }

            public int ModelIndex { get; set; } = -1;

            public float Displayed { get; set; }

            public int Seen { get; set; }
        }
    }
}
