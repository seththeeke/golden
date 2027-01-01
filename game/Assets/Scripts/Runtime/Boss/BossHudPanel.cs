using System;
using Golden.Core.Boss;
using Golden.Core.Session;
using Golden.Runtime.Hud;
using Golden.Runtime.Text;
using UnityEngine;

namespace Golden.Runtime.Boss
{
    /// <summary>
    /// The battle panel in place of the container line while an attempt runs (docs/specs/27-final-boss.md rule 3.8): the phase line,
    /// the timer as <c>m:ss</c> rounded up and red from 10 s left, the pile count, and during the storm the wave line; during
    /// <c>INTRO</c>, <c>GROW</c>, <c>RAGE</c> and <c>CONCEDE</c> the phase line only.
    /// </summary>
    public sealed class BossHudPanel : MonoBehaviour, IGameRootConsumer
    {
        /// <summary>The timer turns red at this many seconds left (rule 3.8.3).</summary>
        public const double RedBelowSeconds = 10.0;

        [SerializeField] private HudController? hud;

        private GameSession? _session;
        private int _phase = -1;
        private string _phaseText = string.Empty;
        private long _timerSeconds = -1;
        private string _timerText = string.Empty;
        private int _piles = -1;
        private string _pilesText = string.Empty;
        private int _wave = -1;
        private int _waves = -1;
        private string _waveText = string.Empty;

        /// <inheritdoc/>
        public void Bind(GameSession session)
        {
            _session = session;
            Refresh();
        }

        /// <summary>Sets the HUD; for tests and the builders.</summary>
        internal void Configure(HudController? controller) => hud = controller;

        private void LateUpdate() => Refresh();

        private void OnDisable()
        {
            if (hud != null)
            {
                hud.SetBattlePanel(null, null, false, null, null);
            }
        }

        private void Refresh()
        {
            if (_session == null || hud == null)
            {
                return;
            }

            var boss = _session.Boss;
            var step = boss.Step;
            if (step == BossStep.IDLE)
            {
                hud.SetBattlePanel(null, null, false, null, null);
                return;
            }

            var phase = PhaseText(Math.Max(1, boss.Phase));
            if (step != BossStep.RUN && step != BossStep.DIG && step != BossStep.STORM)
            {
                hud.SetBattlePanel(phase, null, false, null, null);
                return;
            }

            var remaining = boss.TimeRemainingSeconds;
            var wave = step == BossStep.STORM ? WaveText(boss.WavesLaunched) : null;
            hud.SetBattlePanel(phase, TimerText(remaining), remaining <= RedBelowSeconds, PilesText(_session.BossHair.Piles.Count), wave);
        }

        private string PhaseText(int phase)
        {
            if (phase != _phase)
            {
                _phase = phase;
                _phaseText = GameText.BossPhase(phase);
            }

            return _phaseText;
        }

        private string TimerText(double seconds)
        {
            var whole = (long)Math.Ceiling(Math.Max(0.0, seconds));
            if (whole != _timerSeconds)
            {
                _timerSeconds = whole;
                _timerText = GameText.BossTimer(seconds);
            }

            return _timerText;
        }

        private string PilesText(int piles)
        {
            if (piles != _piles)
            {
                _piles = piles;
                _pilesText = GameText.BossPiles(piles);
            }

            return _pilesText;
        }

        private string WaveText(int wave)
        {
            var waves = _session?.Definition.Level.Boss?.Storm.WaveCount ?? 0;
            if (wave != _wave || waves != _waves)
            {
                _wave = wave;
                _waves = waves;
                _waveText = GameText.BossWave(wave, waves);
            }

            return _waveText;
        }
    }
}
