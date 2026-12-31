using UnityEngine;

namespace Golden.Presentation.Characters
{
    /// <summary>The golden retriever's idle: a wagging tail and a panting jaw (docs/specs/26-house-art.md section 4.10).</summary>
    /// <remarks>Moves only the model's <c>Tail</c> and <c>Jaw</c> transforms, which hold no collider; disabling it returns them to rest.</remarks>
    public sealed class DogIdle : MonoBehaviour
    {
        private const float WagDegrees = 32f;
        private const float WagHertz = 2.6f;
        private const float WagLiftDegrees = 6f;
        private const float PantHertz = 2.2f;
        private const float PantDegrees = 7f;

        [SerializeField] private Transform? tail;
        [SerializeField] private Transform? jaw;

        private Quaternion _tailRest = Quaternion.identity;
        private Quaternion _jawRest = Quaternion.identity;
        private float _seconds;
        private bool _captured;

        /// <summary>The tail's current wag from rest, in degrees about its up axis.</summary>
        public float TailWagDegrees { get; private set; }

        /// <summary>How far the jaw is open past rest, in degrees.</summary>
        public float JawOpenDegrees { get; private set; }

        /// <summary>Sets the moving parts; for Editor tooling and tests.</summary>
        internal void Configure(Transform? tail, Transform? jaw)
        {
            this.tail = tail;
            this.jaw = jaw;
            _captured = false;
            Capture();
        }

        private void Awake() => Capture();

        private void Capture()
        {
            if (_captured)
            {
                return;
            }

            if (tail != null)
            {
                _tailRest = tail.localRotation;
            }

            if (jaw != null)
            {
                _jawRest = jaw.localRotation;
            }

            _captured = true;
        }

        private void Update()
        {
            _seconds += Time.deltaTime;
            var wag = Mathf.Sin(2f * Mathf.PI * WagHertz * _seconds);
            TailWagDegrees = WagDegrees * wag;
            if (tail != null)
            {
                tail.localRotation = _tailRest * Quaternion.Euler(-WagLiftDegrees * Mathf.Abs(wag), TailWagDegrees, 0f);
            }

            JawOpenDegrees = PantDegrees * (0.5f + (0.5f * Mathf.Sin(2f * Mathf.PI * PantHertz * _seconds)));
            if (jaw != null)
            {
                jaw.localRotation = _jawRest * Quaternion.Euler(JawOpenDegrees, 0f, 0f);
            }
        }

        private void OnDisable()
        {
            TailWagDegrees = 0f;
            JawOpenDegrees = 0f;
            if (tail != null)
            {
                tail.localRotation = _tailRest;
            }

            if (jaw != null)
            {
                jaw.localRotation = _jawRest;
            }
        }
    }
}
