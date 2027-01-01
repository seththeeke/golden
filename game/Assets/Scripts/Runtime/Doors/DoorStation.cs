using System;
using Golden.Core.Doors;
using Golden.Core.Ids;
using Golden.Core.Session;
using Golden.Runtime.Interaction;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Doors
{
    /// <summary>A door the player opens with E; its box blocks walking and focus until it opens (docs/specs/13-doors.md rules 3.4.1 to 3.4.3); a gated door refuses with Goldie's sign until the level is clean enough (docs/specs/27-final-boss.md rule 3.1.5).</summary>
    public sealed class DoorStation : MonoBehaviour, IInteractable, IGameRootConsumer
    {
        [SerializeField] private DoorAuthoring? door;
        [SerializeField] private BoxCollider? blocker;

        private GameSession? _session;
        private DoorId _doorId;
        private IDisposable? _opened;
        private bool _open;
        private double _signRequired = double.NaN;
        private double _signPercent = double.NaN;
        private string _signText = string.Empty;

        /// <summary>True once the door is open; it never closes.</summary>
        public bool IsOpen => _open;

        /// <summary>The door's id; default until bound.</summary>
        public DoorId DoorId => _doorId;

        /// <summary>The box that fills the doorway while the door is closed.</summary>
        public BoxCollider? Blocker => blocker;

        /// <inheritdoc/>
        public string Prompt => GameText.OpenDoor;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _opened?.Dispose();
            _opened = null;
            _session = null;
            if (door == null)
            {
                return;
            }

            _session = session;
            _doorId = door.DoorId;
            _opened = session.Events.Subscribe<DoorOpened>(OnOpened);
            if (session.Doors.IsOpen(_doorId))
            {
                SetOpen();
            }
        }

        /// <inheritdoc/>
        public bool CanInteract(out string reason)
        {
            if (_session == null)
            {
                reason = string.Empty;
                return false;
            }

            switch (_session.Doors.Check(_doorId))
            {
                case DoorRefusal.NONE:
                    reason = string.Empty;
                    return true;
                case DoorRefusal.BLOCKED_BY_HAIR:
                    reason = GameText.DoorBlocked;
                    return false;
                case DoorRefusal.HOUSE_NOT_CLEAN:
                    reason = SignText(_session);
                    return false;
                default:
                    reason = string.Empty;
                    return false;
            }
        }

        /// <inheritdoc/>
        public void Interact() => _session?.Doors.Open(_doorId);

        /// <summary>Sets the serialized fields; for tests and the playground builder.</summary>
        internal void Configure(DoorAuthoring? authoring, BoxCollider? box)
        {
            door = authoring;
            blocker = box;
        }

        /// <summary>The sign's two lines, rebuilt only when the whole percentage changes, so a steady look allocates nothing per frame.</summary>
        private string SignText(GameSession session)
        {
            var required = session.Definition.Level.Doors[_doorId].RequiredCleanliness;
            var percent = System.Math.Floor(session.Hair.OverallCleanliness * 100);
            if (required != _signRequired || percent != _signPercent)
            {
                _signRequired = required;
                _signPercent = percent;
                _signText = GameText.GoldieSign(required, session.Hair.OverallCleanliness);
            }

            return _signText;
        }

        private void OnOpened(DoorOpened opened)
        {
            if (opened.DoorId == _doorId)
            {
                SetOpen();
            }
        }

        /// <summary>Turns the blocker off at once, so the doorway is passable in the frame the door opens.</summary>
        private void SetOpen()
        {
            _open = true;
            if (blocker != null)
            {
                blocker.enabled = false;
            }
        }

        private void OnDestroy() => _opened?.Dispose();
    }
}
