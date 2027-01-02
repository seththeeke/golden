using UnityEngine;

namespace Golden.Presentation.Boss
{
    /// <summary>Goldie's dog flap (docs/specs/31-goldie-art.md rule 3.1.3): swings up on its top hinge as she nears it, the farther the closer she is, and flaps shut behind her with a little bounce.</summary>
    public sealed class DogFlapSwing : MonoBehaviour
    {
        private const float OpenDegrees = 75f;
        private const float ReachMeters = 3f;

        [SerializeField] private Transform? flap;
        private GoldieView? _goldie;
        private Quaternion _rest;
        private float _angle;
        private float _velocity;

        /// <summary>How far the flap stands open, 0 shut to 1 fully up.</summary>
        public float Openness => Mathf.Clamp01(Mathf.Abs(_angle) / OpenDegrees);

        /// <summary>Sets the flap; for the builders.</summary>
        internal void Configure(Transform flapPart) => flap = flapPart;

        private void Start()
        {
            if (flap != null)
            {
                _rest = flap.localRotation;
            }

            _goldie = transform.root.GetComponentInChildren<GoldieView>(true);
        }

        private void Update()
        {
            if (flap == null)
            {
                return;
            }

            var target = 0f;
            if (_goldie != null && _goldie.IsVisible)
            {
                var toGoldie = _goldie.transform.position - flap.position;
                var reach = ReachMeters * Mathf.Max(1f, _goldie.Scale);
                var near = Mathf.Clamp01(1f - (toGoldie.magnitude / reach));
                // It swings away from her: inward while she comes in, outward as she leaves.
                var side = Vector3.Dot(toGoldie, transform.forward) > 0f ? 1f : -1f;
                target = side * OpenDegrees * near;
            }

            // A damped spring, so the flap overshoots and settles like a real one.
            var force = ((target - _angle) * 90f) - (_velocity * 9f);
            _velocity += force * Time.deltaTime;
            _angle += _velocity * Time.deltaTime;
            flap.localRotation = _rest * Quaternion.Euler(-_angle, 0f, 0f);
        }
    }
}
