using System;
using System.Collections.Generic;
using Golden.Core.Definitions;
using Golden.Core.Ids;
using NUnit.Framework;

namespace Golden.Core.Tests.Definitions
{
    public sealed class CatalogTests
    {
        private sealed class Item
        {
            public Item(string id, int value)
            {
                Id = new EquipmentId(id);
                Value = value;
            }

            public EquipmentId Id { get; }
            public int Value { get; }
        }

        private static Catalog<EquipmentId, Item> Make(params Item[] items) => new Catalog<EquipmentId, Item>(items, i => i.Id);

        [Test]
        public void KeepsInputOrder()
        {
            var catalog = Make(new Item("c", 1), new Item("a", 2), new Item("b", 3));
            CollectionAssert.AreEqual(new[] { "c", "a", "b" }, new List<Item>(catalog.Items).ConvertAll(i => i.Id.Value));
            Assert.AreEqual(3, catalog.Count);
        }

        [Test]
        public void FindsKnownIds()
        {
            var catalog = Make(new Item("broom", 5));
            Assert.AreEqual(5, catalog[new EquipmentId("broom")].Value);
            Assert.IsTrue(catalog.TryGet(new EquipmentId("broom"), out var item));
            Assert.AreEqual(5, item.Value);
            Assert.IsTrue(catalog.Contains(new EquipmentId("broom")));
        }

        [Test]
        public void RejectsUnknownIds()
        {
            var catalog = Make(new Item("broom", 5));
            var error = Assert.Throws<KeyNotFoundException>(() => _ = catalog[new EquipmentId("mop")]);
            StringAssert.Contains("mop", error!.Message);
            Assert.IsFalse(catalog.TryGet(new EquipmentId("mop"), out _));
            Assert.IsFalse(catalog.Contains(new EquipmentId("mop")));
        }

        [Test]
        public void RejectsDuplicateIds()
        {
            var error = Assert.Throws<ArgumentException>(() => Make(new Item("broom", 1), new Item("broom", 2)));
            StringAssert.Contains("broom", error!.Message);
        }
    }
}
