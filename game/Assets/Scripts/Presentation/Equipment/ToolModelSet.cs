using System;
using System.Collections.Generic;
using UnityEngine;

namespace Golden.Presentation.Equipment
{
    /// <summary>The Blender model of each tool kind (docs/specs/27-tool-art.md rule 3.1.1).</summary>
    public sealed class ToolModelSet : ScriptableObject
    {
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        /// <summary>The model prefab drawn for <paramref name="kind"/>.</summary>
        public bool TryGet(ToolModelKind kind, out GameObject model)
        {
            foreach (var entry in entries)
            {
                if (entry.Kind == kind && entry.Model != null)
                {
                    model = entry.Model;
                    return true;
                }
            }

            model = null!;
            return false;
        }

        /// <summary>Sets the models; for Editor tooling and tests.</summary>
        internal void Configure(IEnumerable<(ToolModelKind Kind, GameObject Model)> models)
        {
            var list = new List<Entry>();
            foreach (var (kind, model) in models)
            {
                list.Add(new Entry(kind, model));
            }

            entries = list.ToArray();
        }

        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private ToolModelKind kind;
            [SerializeField] private GameObject? model;

            public Entry(ToolModelKind kind, GameObject model)
            {
                this.kind = kind;
                this.model = model;
            }

            public ToolModelKind Kind => kind;

            public GameObject? Model => model;
        }
    }
}
