using System;
using System.Collections.Generic;
using Golden.Core.Ids;
using NUnit.Framework;

namespace Golden.Core.Tests.Ids
{
    public sealed class IdTests
    {
        public sealed class IdKind
        {
            public IdKind(string name, Func<string, object> create, Func<object, object, bool> equalsOperator, Func<object, object, bool> notEqualsOperator, Func<object, object, int> compare)
            {
                Name = name;
                Create = create;
                EqualsOperator = equalsOperator;
                NotEqualsOperator = notEqualsOperator;
                Compare = compare;
            }

            public string Name { get; }
            public Func<string, object> Create { get; }
            public Func<object, object, bool> EqualsOperator { get; }
            public Func<object, object, bool> NotEqualsOperator { get; }
            public Func<object, object, int> Compare { get; }

            public override string ToString() => Name;
        }

        private static IEnumerable<IdKind> Kinds()
        {
            yield return new IdKind(nameof(ZoneId), v => new ZoneId(v), (a, b) => (ZoneId)a == (ZoneId)b, (a, b) => (ZoneId)a != (ZoneId)b, (a, b) => ((ZoneId)a).CompareTo((ZoneId)b));
            yield return new IdKind(nameof(RoomId), v => new RoomId(v), (a, b) => (RoomId)a == (RoomId)b, (a, b) => (RoomId)a != (RoomId)b, (a, b) => ((RoomId)a).CompareTo((RoomId)b));
            yield return new IdKind(nameof(LevelId), v => new LevelId(v), (a, b) => (LevelId)a == (LevelId)b, (a, b) => (LevelId)a != (LevelId)b, (a, b) => ((LevelId)a).CompareTo((LevelId)b));
            yield return new IdKind(nameof(EquipmentId), v => new EquipmentId(v), (a, b) => (EquipmentId)a == (EquipmentId)b, (a, b) => (EquipmentId)a != (EquipmentId)b, (a, b) => ((EquipmentId)a).CompareTo((EquipmentId)b));
            yield return new IdKind(nameof(ContainerId), v => new ContainerId(v), (a, b) => (ContainerId)a == (ContainerId)b, (a, b) => (ContainerId)a != (ContainerId)b, (a, b) => ((ContainerId)a).CompareTo((ContainerId)b));
            yield return new IdKind(nameof(UpgradeId), v => new UpgradeId(v), (a, b) => (UpgradeId)a == (UpgradeId)b, (a, b) => (UpgradeId)a != (UpgradeId)b, (a, b) => ((UpgradeId)a).CompareTo((UpgradeId)b));
            yield return new IdKind(nameof(CatalogItemId), v => new CatalogItemId(v), (a, b) => (CatalogItemId)a == (CatalogItemId)b, (a, b) => (CatalogItemId)a != (CatalogItemId)b, (a, b) => ((CatalogItemId)a).CompareTo((CatalogItemId)b));
        }

        [TestCaseSource(nameof(Kinds))]
        public void AcceptsValidIds(IdKind kind)
        {
            foreach (var value in new[] { "a", "a-1", "handheld-vacuum", new string('a', 64) })
            {
                Assert.AreEqual(value, kind.Create(value).ToString());
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void RejectsInvalidIds(IdKind kind)
        {
            foreach (var value in new[] { null, "", "A", "a_b", "-a", "a-", "a--b", new string('a', 65) })
            {
                var error = Assert.Throws<ArgumentException>(() => kind.Create(value!));
                StringAssert.Contains(kind.Name, error!.Message);
                StringAssert.Contains(value ?? "null", error.Message);
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void ComparesByOrdinalValue(IdKind kind)
        {
            var a = kind.Create("alpha");
            var b = kind.Create("beta");
            var a2 = kind.Create("alpha");
            Assert.IsTrue(kind.EqualsOperator(a, a2));
            Assert.IsFalse(kind.EqualsOperator(a, b));
            Assert.IsTrue(kind.NotEqualsOperator(a, b));
            Assert.IsFalse(kind.NotEqualsOperator(a, a2));
            Assert.IsTrue(a.Equals(a2));
            Assert.IsFalse(a.Equals("alpha"));
            Assert.AreEqual(a.GetHashCode(), a2.GetHashCode());
            Assert.Less(kind.Compare(a, b), 0);
            Assert.Greater(kind.Compare(b, a), 0);
            Assert.AreEqual(0, kind.Compare(a, a2));
        }

        [Test]
        public void DefaultIdIsEmptyAndHashesToZero()
        {
            Assert.AreEqual(string.Empty, default(ZoneId).ToString());
            Assert.AreEqual(0, default(ZoneId).GetHashCode());
            Assert.AreEqual(string.Empty, default(RoomId).ToString());
            Assert.AreEqual(0, default(RoomId).GetHashCode());
            Assert.AreEqual(string.Empty, default(LevelId).ToString());
            Assert.AreEqual(0, default(LevelId).GetHashCode());
            Assert.AreEqual(string.Empty, default(EquipmentId).ToString());
            Assert.AreEqual(0, default(EquipmentId).GetHashCode());
            Assert.AreEqual(string.Empty, default(ContainerId).ToString());
            Assert.AreEqual(0, default(ContainerId).GetHashCode());
            Assert.AreEqual(string.Empty, default(UpgradeId).ToString());
            Assert.AreEqual(0, default(UpgradeId).GetHashCode());
            Assert.AreEqual(string.Empty, default(CatalogItemId).ToString());
            Assert.AreEqual(0, default(CatalogItemId).GetHashCode());
        }

        [Test]
        public void IdFormatValidatesWithoutThrowing()
        {
            Assert.IsTrue(IdFormat.IsValid("a1-b2"));
            Assert.IsFalse(IdFormat.IsValid(null));
            Assert.AreEqual("ok", IdFormat.Require("ok", "X"));
        }
    }
}
