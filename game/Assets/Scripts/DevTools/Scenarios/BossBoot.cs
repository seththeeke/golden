using System;
using System.Globalization;
using Golden.DevTools.Panel;
using Golden.Runtime.Root;
using UnityEngine;

namespace Golden.DevTools.Scenarios
{
    /// <summary>Runs <c>Boss / Fight from Phase &lt;phase&gt;</c> once the session starts when a development player is started with <c>-boss &lt;phase&gt;</c>, so a build opens straight into the fight (docs/specs/27-final-boss.md rule 7.7).</summary>
    public sealed class BossBoot : MonoBehaviour
    {
        private const string BossFlag = "-boss";
        private const int FirstPhase = 1;
        private const int LastPhase = 3;

        [SerializeField] private DevPanel? panel;

        private int? _phase;

        /// <summary>True once the fight was started.</summary>
        public bool Started { get; private set; }

        /// <summary>The phase named on the command line, or null when the flag is missing or its value is not 1 to 3.</summary>
        internal static int? RequestedPhase(string[] args)
        {
            var index = Array.IndexOf(args, BossFlag);
            if (index < 0 || index + 1 >= args.Length)
            {
                return null;
            }

            return int.TryParse(args[index + 1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var phase) && phase >= FirstPhase && phase <= LastPhase
                ? phase
                : (int?)null;
        }

        /// <summary>Sets the phase in place of the command line; for tests.</summary>
        internal void Request(int? phase)
        {
            _phase = phase;
            Started = false;
        }

        /// <summary>Sets the panel; for tests and the builders.</summary>
        internal void Configure(DevPanel? devPanel) => panel = devPanel;

        private void Awake()
        {
            _phase = RequestedPhase(Environment.GetCommandLineArgs());
            if (panel == null)
            {
                panel = GetComponent<DevPanel>();
            }
        }

        private void LateUpdate()
        {
            if (_phase == null || Started || panel == null)
            {
                return;
            }

            var root = FindAnyObjectByType<GameRoot>();
            if (root == null || root.Session == null)
            {
                return;
            }

            Started = true;
            panel.Execute("Boss", "Fight from Phase " + _phase.Value.ToString(CultureInfo.InvariantCulture));
        }
    }
}
