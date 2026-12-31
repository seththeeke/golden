using System;
using Golden.Core.Scenarios;
using UnityEngine;

namespace Golden.DevTools.Scenarios
{
    /// <summary>Every scenario file as a <see cref="TextAsset"/>, so development players include them (docs/specs/11-playground.md rule 3.1.2).</summary>
    [CreateAssetMenu(menuName = "Golden/Scenario Library")]
    public sealed class ScenarioLibrary : ScriptableObject
    {
        [SerializeField] private TextAsset[] scenarios = Array.Empty<TextAsset>();

        /// <summary>Parses the scenario named <paramref name="name"/>; false when no file has that name. Throws <see cref="ScenarioFormatException"/> for a malformed file.</summary>
        public bool TryGet(string name, out Scenario scenario)
        {
            foreach (var file in scenarios)
            {
                if (file != null && file.name == name)
                {
                    scenario = ScenarioParser.Parse(file.text);
                    return true;
                }
            }

            scenario = null!;
            return false;
        }

        /// <summary>Sets the files; for the builder.</summary>
        internal void Configure(TextAsset[] files) => scenarios = files;
    }
}
