using System;
using System.Collections.Generic;

namespace Golden.Core.Definitions
{
    /// <summary>An immutable ordered collection keyed by id, in the order the items were given.</summary>
    public sealed class Catalog<TId, TItem> where TId : struct
    {
        private readonly Dictionary<TId, TItem> _byId = new Dictionary<TId, TItem>();
        private readonly List<TItem> _items = new List<TItem>();

        /// <summary>Builds the catalog; throws <see cref="ArgumentException"/> naming the id when two items share one.</summary>
        public Catalog(IEnumerable<TItem> items, Func<TItem, TId> idOf)
        {
            foreach (var item in items)
            {
                var id = idOf(item);
                if (_byId.ContainsKey(id))
                {
                    throw new ArgumentException($"Duplicate id {id} in catalog of {typeof(TItem).Name}.", nameof(items));
                }

                _byId.Add(id, item);
                _items.Add(item);
            }
        }

        /// <summary>Every item, in input order.</summary>
        public IReadOnlyList<TItem> Items => _items;

        /// <summary>The number of items.</summary>
        public int Count => _items.Count;

        /// <summary>The item with <paramref name="id"/>; throws <see cref="KeyNotFoundException"/> naming the id when there is none.</summary>
        public TItem this[TId id] =>
            _byId.TryGetValue(id, out var item) ? item : throw new KeyNotFoundException($"No {typeof(TItem).Name} with id {id}.");

        /// <summary>Finds the item with <paramref name="id"/>; false when there is none.</summary>
        public bool TryGet(TId id, out TItem item) => _byId.TryGetValue(id, out item!);

        /// <summary>True when an item has <paramref name="id"/>.</summary>
        public bool Contains(TId id) => _byId.ContainsKey(id);
    }
}
