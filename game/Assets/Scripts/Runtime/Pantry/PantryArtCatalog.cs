using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using UnityEngine;

namespace Golden.Runtime.Pantry
{
    /// <summary>The pantry's image for each offer, keyed by offer id (docs/specs/28-pantry-menu.md rule 3.3.1).</summary>
    public sealed class PantryArtCatalog : ScriptableObject
    {
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        /// <summary>Finds the image of offer <paramref name="id"/>; false when the catalog has none.</summary>
        public bool TryGet(CatalogItemId id, out Texture2D image)
        {
            foreach (var entry in entries)
            {
                if (entry != null && entry.Image != null && string.Equals(entry.OfferId, id.Value, StringComparison.Ordinal))
                {
                    image = entry.Image;
                    return true;
                }
            }

            image = null!;
            return false;
        }

        /// <summary>Replaces every entry; for the baker and tests.</summary>
        internal void Configure(IEnumerable<(string OfferId, Texture2D Image)> images)
        {
            var list = new List<Entry>();
            foreach (var (offerId, image) in images)
            {
                list.Add(new Entry(offerId, image));
            }

            entries = list.ToArray();
        }

        /// <summary>One offer's image.</summary>
        [Serializable]
        private sealed class Entry
        {
            [SerializeField] private string offerId = string.Empty;
            [SerializeField] private Texture2D? image;

            public Entry(string offerId, Texture2D image)
            {
                this.offerId = offerId;
                this.image = image;
            }

            public string OfferId => offerId;

            public Texture2D? Image => image;
        }
    }
}
