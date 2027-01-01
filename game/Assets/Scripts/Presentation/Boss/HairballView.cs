using System;
using System.Collections.Generic;
using Golden.Core.Boss;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>Flies a ball of hair along an arc from Goldie to its target for each <see cref="HairballLaunched"/>, over its flight time, and takes it away when it lands (docs/specs/27-final-boss.md rule 3.7.2).</summary>
    public sealed class HairballView : MonoBehaviour, IGameRootConsumer
    {
        private const float BallDiameter = 0.8f;
        private const float MinArcMeters = 2f;
        private const float ArcPerMeter = 0.25f;

        [SerializeField] private Material? hairMaterial;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Flight> _flights = new List<Flight>();
        private readonly Stack<Transform> _pool = new Stack<Transform>();

        /// <summary>The hairballs in the air.</summary>
        public int InFlight => _flights.Count;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Unsubscribe();
            EndAll();
            _subscriptions.Add(session.Events.Subscribe<HairballLaunched>(OnLaunched));
            _subscriptions.Add(session.Events.Subscribe<HairballLanded>(landed => End(landed.Id)));
            _subscriptions.Add(session.Events.Subscribe<BossHairCleared>(_ => EndAll()));
        }

        /// <summary>Sets the material; for tests and the builders.</summary>
        internal void Configure(Material? hair) => hairMaterial = hair;

        private void OnLaunched(HairballLaunched launched)
        {
            var from = new Vector3(launched.From.X, launched.From.Y, launched.From.Z);
            var to = new Vector3(launched.To.X, launched.To.Y, launched.To.Z);
            var ball = _pool.Count > 0 ? _pool.Pop() : NewBall();
            ball.gameObject.SetActive(true);
            ball.position = from;
            var arc = Mathf.Max(MinArcMeters, Vector3.Distance(from, to) * ArcPerMeter);
            _flights.Add(new Flight(launched.Id, ball, from, to, arc, Mathf.Max(0.01f, (float)launched.FlightSeconds)));
        }

        private Transform NewBall()
        {
            var renderer = PrimitiveFactory.Create(PrimitiveType.Sphere, "Hairball", transform, hairMaterial, true);
            renderer.transform.localScale = Vector3.one * BallDiameter;
            return renderer.transform;
        }

        private void Update()
        {
            for (var i = _flights.Count - 1; i >= 0; i--)
            {
                var flight = _flights[i];
                flight.Seconds += Time.deltaTime;
                var t = Mathf.Clamp01(flight.Seconds / flight.Duration);
                flight.Ball.position = Vector3.Lerp(flight.From, flight.To, t) + (Vector3.up * (4f * flight.Arc * t * (1f - t)));
                if (t >= 1f)
                {
                    Release(i);
                }
            }
        }

        private void End(int id)
        {
            for (var i = _flights.Count - 1; i >= 0; i--)
            {
                if (_flights[i].Id == id)
                {
                    Release(i);
                }
            }
        }

        private void EndAll()
        {
            for (var i = _flights.Count - 1; i >= 0; i--)
            {
                Release(i);
            }
        }

        private void Release(int index)
        {
            var ball = _flights[index].Ball;
            _flights.RemoveAt(index);
            ball.gameObject.SetActive(false);
            _pool.Push(ball);
        }

        private void Unsubscribe()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDestroy() => Unsubscribe();

        /// <summary>One hairball in the air.</summary>
        private sealed class Flight
        {
            public Flight(int id, Transform ball, Vector3 from, Vector3 to, float arc, float duration)
            {
                Id = id;
                Ball = ball;
                From = from;
                To = to;
                Arc = arc;
                Duration = duration;
            }

            public int Id { get; }

            public Transform Ball { get; }

            public Vector3 From { get; }

            public Vector3 To { get; }

            public float Arc { get; }

            public float Duration { get; }

            public float Seconds { get; set; }
        }
    }
}
