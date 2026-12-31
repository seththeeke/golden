using System;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Session;
using UnityEngine;

namespace Golden.Presentation.Doors
{
    /// <summary>Slides a door's panel into the wall when the door opens (docs/specs/13-doors.md rule 3.4.4).</summary>
    public sealed class DoorView : MonoBehaviour, IGameRootConsumer
    {
        private const float SlideSeconds = 0.4f;

        [SerializeField] private string doorId = "";
        [SerializeField] private Transform? panel;
        [SerializeField] private float slideDirection = 1f;

        private IDisposable? _opened;
        private GameSession? _session;
        private bool _built;
        private Vector3 _closedPosition;
        private bool _sliding;
        private float _seconds;
        private float _fraction;

        /// <summary>True while the panel is moving.</summary>
        public bool IsSliding => _sliding;

        /// <summary>How far the panel has slid: 0 closed, 1 open.</summary>
        public float OpenFraction => _fraction;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            EnsureBuilt();
            _session = session;
            _opened?.Dispose();
            _opened = null;
            if (!IdFormat.IsValid(doorId))
            {
                return;
            }

            var id = new DoorId(doorId);
            _opened = session.Events.Subscribe<DoorOpened>(opened =>
            {
                if (opened.DoorId == id)
                {
                    StartSlide();
                }
            });
            if (session.Doors.IsOpen(id))
            {
                _sliding = false;
                SetFraction(1f);
            }
        }

        /// <summary>Sets the serialized fields; for tests and the playground builder.</summary>
        internal void Configure(string door, Transform? panelTransform, float direction)
        {
            doorId = door;
            panel = panelTransform;
            slideDirection = direction;
            _built = false;
        }

        /// <summary>Smooth-step easing: 3t^2 - 2t^3.</summary>
        private static float SmoothStep(float t) => t * t * (3f - (2f * t));

        private void Awake() => EnsureBuilt();

        private void EnsureBuilt()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            if (panel != null)
            {
                _closedPosition = panel.localPosition;
            }
        }

        private void StartSlide()
        {
            if (_fraction >= 1f)
            {
                return;
            }

            _sliding = true;
            _seconds = 0f;
        }

        private void Update()
        {
            if (!_sliding)
            {
                return;
            }

            _seconds += Time.deltaTime;
            var progress = Mathf.Clamp01(_seconds / SlideSeconds);
            _sliding = progress < 1f;
            SetFraction(SmoothStep(progress));
        }

        /// <summary>Places the panel <paramref name="fraction"/> of its width along its local x, in the slide direction.</summary>
        private void SetFraction(float fraction)
        {
            _fraction = fraction;
            if (panel != null)
            {
                var width = panel.localScale.x;
                panel.localPosition = _closedPosition + new Vector3(slideDirection * width * fraction, 0f, 0f);
            }
        }

        /// <summary>The panel is the door's gray box, so while presentation is hidden it stays visible and snaps to the simulated state instead of sliding (docs/specs/10-hud-and-devtools.md rule 3.4.5).</summary>
        private void OnDisable()
        {
            _sliding = false;
            if (_session != null && IdFormat.IsValid(doorId) && _session.Doors.IsOpen(new DoorId(doorId)))
            {
                SetFraction(1f);
            }
        }

        private void OnDestroy() => _opened?.Dispose();
    }
}
