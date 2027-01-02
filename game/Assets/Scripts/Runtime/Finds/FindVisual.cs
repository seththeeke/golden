using System;
using Golden.Core.Finds;
using UnityEngine;

namespace Golden.Runtime.Finds
{
    /// <summary>
    /// One find on the floor: the pop out of the heap, the idle turn, bob and glint, and the flight to the player
    /// (docs/specs/31-hair-finds.md rules 3.5.2, 3.6.1 and 3.6.2). It moves only its own transform and its <c>Body</c> child.
    /// </summary>
    public sealed class FindVisual : MonoBehaviour
    {
        /// <summary>The pop's length in seconds at a <see cref="FindsDefinition.PopSeconds"/> of 0.9: the arc, then two bounces.</summary>
        public const float ArcSeconds = 0.55f;

        /// <summary>The first bounce's length.</summary>
        public const float FirstBounceSeconds = 0.22f;

        /// <summary>The second bounce's length.</summary>
        public const float SecondBounceSeconds = 0.13f;

        /// <summary>The arc's apex above the higher of the launch and resting points.</summary>
        public const float PopApexMeters = 0.7f;

        /// <summary>How long the flight to the player takes.</summary>
        public const float FlightSeconds = 0.25f;

        /// <summary>The size a find shrinks to as it reaches the player.</summary>
        public const float FlightEndScale = 0.3f;

        private const float FirstBounceMeters = 0.12f;
        private const float SecondBounceMeters = 0.04f;
        private const float CoinSpinDegreesPerSecond = 540f;
        private const float BundleTumbleDegreesPerSecond = 360f;
        private const float RestTurnDegreesPerSecond = 90f;
        private const float BobMeters = 0.03f;
        private const float BobHertz = 0.8f;
        private const float GlintEverySeconds = 1.6f;
        private const float GlintSeconds = 0.15f;

        [SerializeField] private FindKind kind;
        [SerializeField] private Transform? body;
        [SerializeField] private Renderer? glint;

        private Phase _phase = Phase.IDLE;
        private float _elapsed;
        private float _popScale = 1f;
        private Vector3 _launch;
        private Vector3 _rest;
        private Transform? _target;
        private Vector3 _flightStart;
        private Action? _arrived;

        private enum Phase
        {
            IDLE,
            POP,
            REST,
            FLIGHT,
        }

        /// <summary>The find's id in the simulation.</summary>
        public int Id { get; private set; }

        /// <summary>What it holds.</summary>
        public FindKind Kind => kind;

        /// <summary>True once it has settled on the floor and is not yet flying.</summary>
        public bool Pickable => _phase == Phase.REST;

        /// <summary>True while it flies to the player.</summary>
        public bool Flying => _phase == Phase.FLIGHT;

        /// <summary>Where it rests on the floor.</summary>
        public Vector3 RestPoint => _rest;

        /// <summary>Sets the kind and parts; for the prefab builder.</summary>
        internal void Configure(FindKind findKind, Transform bodyPart, Renderer? glintPart)
        {
            kind = findKind;
            body = bodyPart;
            glint = glintPart;
        }

        /// <summary>Pops the find <paramref name="id"/> from <paramref name="launch"/> to <paramref name="rest"/> over <paramref name="popSeconds"/>.</summary>
        internal void Pop(int id, Vector3 launch, Vector3 rest, float popSeconds)
        {
            Id = id;
            _launch = launch;
            _rest = rest;
            _popScale = Mathf.Max(0.01f, popSeconds) / (ArcSeconds + FirstBounceSeconds + SecondBounceSeconds);
            _elapsed = 0f;
            _phase = Phase.POP;
            transform.position = launch;
            Apply();
        }

        /// <summary>Shows the find <paramref name="id"/> settled at <paramref name="rest"/>, as a loaded find is.</summary>
        internal void Rest(int id, Vector3 rest)
        {
            Id = id;
            _rest = rest;
            Settle();
        }

        /// <summary>Flies to 1 m above <paramref name="target"/> and calls <paramref name="arrived"/> on arrival.</summary>
        internal void Fly(Transform target, Action arrived)
        {
            _target = target;
            _arrived = arrived;
            _flightStart = transform.position;
            _elapsed = 0f;
            _phase = Phase.FLIGHT;
        }

        /// <summary>Puts a find whose pickup was refused back on the floor at <paramref name="rest"/>.</summary>
        internal void Drop(Vector3 rest)
        {
            _rest = rest;
            Settle();
        }

        /// <summary>Advances the motion by <paramref name="deltaSeconds"/>; Update calls it with the frame's time.</summary>
        internal void Step(float deltaSeconds)
        {
            _elapsed += deltaSeconds;
            Apply();
        }

        private void Update() => Step(Time.deltaTime);

        private void Settle()
        {
            _phase = Phase.REST;
            _elapsed = 0f;
            transform.localScale = Vector3.one;
            Apply();
        }

        private void Apply()
        {
            switch (_phase)
            {
                case Phase.POP:
                    ApplyPop();
                    break;
                case Phase.REST:
                    ApplyRest();
                    break;
                case Phase.FLIGHT:
                    ApplyFlight();
                    break;
            }
        }

        private void ApplyPop()
        {
            var arc = ArcSeconds * _popScale;
            var first = FirstBounceSeconds * _popScale;
            var second = SecondBounceSeconds * _popScale;
            var spin = kind == FindKind.COIN ? CoinSpinDegreesPerSecond : BundleTumbleDegreesPerSecond;
            if (_elapsed < arc)
            {
                var u = _elapsed / arc;
                var apex = Mathf.Max(_launch.y, _rest.y) + PopApexMeters;
                var lift = apex - ((_launch.y + _rest.y) * 0.5f);
                var position = Vector3.Lerp(_launch, _rest, u);
                position.y += 4f * lift * u * (1f - u);
                transform.position = position;
                SetBody(Quaternion.AngleAxis(spin * _elapsed, kind == FindKind.COIN ? Vector3.up : Vector3.right), 0f);
                return;
            }

            var t = _elapsed - arc;
            if (t < first + second)
            {
                var inFirst = t < first;
                var v = inFirst ? t / first : (t - first) / second;
                var height = inFirst ? FirstBounceMeters : SecondBounceMeters;
                transform.position = _rest + (Vector3.up * (4f * height * v * (1f - v)));
                var settle = 1f - Mathf.Clamp01(t / (first + second));
                SetBody(Quaternion.AngleAxis(spin * _elapsed * settle, kind == FindKind.COIN ? Vector3.up : Vector3.right), 0f);
                return;
            }

            Settle();
        }

        private void ApplyRest()
        {
            transform.position = _rest;
            transform.rotation = Quaternion.AngleAxis(RestTurnDegreesPerSecond * _elapsed, Vector3.up);
            SetBody(Quaternion.identity, BobMeters * 0.5f * (1f + Mathf.Sin(2f * Mathf.PI * BobHertz * _elapsed)));
            if (glint != null)
            {
                glint.enabled = kind == FindKind.COIN && Mathf.Repeat(_elapsed, GlintEverySeconds) < GlintSeconds;
                var view = Camera.main;
                if (view != null)
                {
                    glint.transform.rotation = Quaternion.LookRotation(glint.transform.position - view.transform.position);
                }
            }
        }

        private void ApplyFlight()
        {
            var u = Mathf.Clamp01(_elapsed / FlightSeconds);
            var eased = 1f - ((1f - u) * (1f - u));
            var end = _target != null ? _target.position + Vector3.up : _flightStart;
            transform.position = Vector3.Lerp(_flightStart, end, eased);
            transform.localScale = Vector3.one * Mathf.Lerp(1f, FlightEndScale, eased);
            if (glint != null)
            {
                glint.enabled = false;
            }

            if (u >= 1f)
            {
                _phase = Phase.IDLE;
                var arrived = _arrived;
                _arrived = null;
                arrived?.Invoke();
            }
        }

        private void SetBody(Quaternion rotation, float lift)
        {
            if (body != null)
            {
                body.localRotation = rotation;
                body.localPosition = new Vector3(0f, lift, 0f);
            }
        }
    }
}
