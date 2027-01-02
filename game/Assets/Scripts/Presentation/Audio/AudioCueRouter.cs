using System;
using System.Collections.Generic;
using Golden.Core.Boss;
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
    /// <summary>Turns session events into cues, and Goldie's bark, roar and whimper into theirs as her pose reaches them (docs/specs/12-audio-feedback.md rule 3.1, docs/specs/27-final-boss.md section 6); never reads input.</summary>
    public sealed class AudioCueRouter : MonoBehaviour, IGameRootConsumer
    {
        private const double MinLandFallMeters = 0.5;
        private const float WarningPitchBase = 0.5f;
        private const float WarningPitchPerThreshold = 0.75f;

        [SerializeField] private AudioCuePlayer? player;
        [SerializeField] private AudioCueBank? bank;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private int _collectLoop;
        private GameSession? _session;
        private GoldieAction _goldieAction = GoldieAction.HIDDEN;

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
            _subscriptions.Add(events.Subscribe<Golden.Core.Finds.FindSpawned>(_ => Play(AudioCueId.FIND_POP)));
            _subscriptions.Add(events.Subscribe<Golden.Core.Finds.FindCollected>(_ => Play(AudioCueId.FIND_PICKUP)));
            _subscriptions.Add(events.Subscribe<DoorGateReached>(_ => Play(AudioCueId.SIGN_DROP)));
            _subscriptions.Add(events.Subscribe<BossPhaseWon>(_ => Play(AudioCueId.BOSS_PHASE_WON)));
            _subscriptions.Add(events.Subscribe<HairballLaunched>(_ => Play(AudioCueId.HAIRBALL_LAUNCH)));
            _subscriptions.Add(events.Subscribe<HairballLanded>(_ => Play(AudioCueId.HAIRBALL_LAND)));
            _subscriptions.Add(events.Subscribe<PlayerSplatted>(_ => Play(AudioCueId.SPLAT)));
            _subscriptions.Add(events.Subscribe<BossVictory>(_ => Play(AudioCueId.VICTORY_RISE)));
            _session = session;
            _goldieAction = session.Boss.Goldie.Action;
        }

        /// <summary>Plays the cue of the action Goldie's pose has just reached: <c>BARK</c>, <c>ROAR</c> or <c>BELLY_UP</c>.</summary>
        private void Update()
        {
            if (_session == null)
            {
                return;
            }

            var action = _session.Boss.Goldie.Action;
            if (action == _goldieAction)
            {
                return;
            }

            _goldieAction = action;
            switch (action)
            {
                case GoldieAction.BARK:
                    Play(AudioCueId.BOSS_BARK);
                    break;
                case GoldieAction.ROAR:
                    Play(AudioCueId.BOSS_ROAR);
                    break;
                case GoldieAction.BELLY_UP:
                    Play(AudioCueId.BOSS_WHIMPER);
                    break;
            }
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
