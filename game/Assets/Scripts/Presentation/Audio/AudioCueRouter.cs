using System;
using System.Collections.Generic;
using Golden.Core.Collection;
using Golden.Core.Containers;
using Golden.Core.Doors;
using Golden.Core.Economy;
using Golden.Core.Market;
using Golden.Core.Session;
using Golden.Core.Shell;
using UnityEngine;

namespace Golden.Presentation.Audio
{
    /// <summary>Turns session events into cues; never reads input or state (docs/specs/12-audio-feedback.md rule 3.1).</summary>
    public sealed class AudioCueRouter : MonoBehaviour, IGameRootConsumer
    {
        private const double MinLandFallMeters = 0.5;
        private const float WarningPitchBase = 0.5f;
        private const float WarningPitchPerThreshold = 0.75f;

        [SerializeField] private AudioCuePlayer? player;
        [SerializeField] private AudioCueBank? bank;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private int _collectLoop;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            Unsubscribe();
            var events = session.Events;
            _subscriptions.Add(events.Subscribe<PlayerStepped>(_ => Play(AudioCueId.FOOTSTEP)));
            _subscriptions.Add(events.Subscribe<PlayerJumped>(_ => Play(AudioCueId.JUMP)));
            _subscriptions.Add(events.Subscribe<PlayerLanded>(OnLanded));
            _subscriptions.Add(events.Subscribe<ToolActivated>(_ => Play(AudioCueId.TOOL_SWING)));
            _subscriptions.Add(events.Subscribe<ToolUsed>(OnToolUsed));
            _subscriptions.Add(events.Subscribe<CollectingChanged>(OnCollectingChanged));
            _subscriptions.Add(events.Subscribe<CollectionDenied>(_ => Play(AudioCueId.COLLECT_DENIED)));
            _subscriptions.Add(events.Subscribe<ContainerThresholdReached>(OnThreshold));
            _subscriptions.Add(events.Subscribe<HairDeposited>(_ => Play(AudioCueId.DEPOSIT)));
            _subscriptions.Add(events.Subscribe<ItemPurchased>(_ => Play(AudioCueId.PURCHASE)));
            _subscriptions.Add(events.Subscribe<PurchaseRejected>(_ => Play(AudioCueId.PURCHASE_DENIED)));
            _subscriptions.Add(events.Subscribe<PanelToggled>(toggled => Play(toggled.IsOpen ? AudioCueId.UI_OPEN : AudioCueId.UI_CLOSE)));
            _subscriptions.Add(events.Subscribe<DoorOpened>(_ => Play(AudioCueId.DOOR_OPEN)));
        }

        /// <summary>Sets the serialized fields; for tests and Editor tooling.</summary>
        internal void Configure(AudioCuePlayer? player, AudioCueBank? bank)
        {
            this.player = player;
            this.bank = bank;
        }

        private void Play(AudioCueId cue, float pitchScale = 1f, AudioClip[]? clips = null)
        {
            if (player != null && isActiveAndEnabled)
            {
                player.Play(cue, pitchScale, clips);
            }
        }

        private void OnLanded(PlayerLanded landed)
        {
            if (landed.FallMeters > MinLandFallMeters)
            {
                Play(AudioCueId.LAND);
            }
        }

        private void OnToolUsed(ToolUsed used) =>
            Play(AudioCueId.COLLECT_USE, 1f, bank != null ? bank.OverrideClips(AudioCueId.COLLECT_USE, used.EquipmentId) : null);

        private void OnCollectingChanged(CollectingChanged changed)
        {
            if (player == null)
            {
                return;
            }

            if (changed.IsCollecting)
            {
                if (_collectLoop == 0 && isActiveAndEnabled)
                {
                    _collectLoop = player.StartLoop(AudioCueId.COLLECT_LOOP, bank != null ? bank.OverrideClips(AudioCueId.COLLECT_LOOP, changed.EquipmentId) : null);
                }
            }
            else
            {
                player.StopLoop(_collectLoop);
                _collectLoop = 0;
            }
        }

        private void OnThreshold(ContainerThresholdReached reached) =>
            Play(AudioCueId.CONTAINER_WARNING, WarningPitchBase + (WarningPitchPerThreshold * (float)reached.Threshold));

        private void Unsubscribe()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDisable()
        {
            if (player != null)
            {
                player.StopLoop(_collectLoop);
            }

            _collectLoop = 0;
        }

        private void OnDestroy() => Unsubscribe();
    }
}
