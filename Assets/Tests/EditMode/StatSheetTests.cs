using NUnit.Framework;
using Riftborn.Core.Stats;

namespace Riftborn.Tests
{
    [TestFixture]
    public class StatSheetTests
    {
        private StatSheet _sheet;

        [SetUp]
        public void SetUp()
        {
            _sheet = new StatSheet();
            _sheet.SetBase(StatType.Attack, 100f);
        }

        [Test]
        public void UsesCatalogDefaultsBeforeAnyBaseIsSet()
        {
            var fresh = new StatSheet();
            Assert.AreEqual(1.5d, fresh.Get(StatType.CritDamage), 0.001d);
            Assert.AreEqual(1.0d, fresh.Get(StatType.AttackSpeed), 0.001d);
        }

        [Test]
        public void FlatAppliesBeforePercent()
        {
            _sheet.AddModifier(StatModifier.Flat(StatType.Attack, 50f), this);
            _sheet.AddModifier(StatModifier.Percent(StatType.Attack, 0.5f), this);

            // (100 + 50) * 1.5, not 100 * 1.5 + 50.
            Assert.AreEqual(225d, _sheet.Get(StatType.Attack), 0.01d);
        }

        [Test]
        public void PercentModifiersSumBeforeApplying()
        {
            _sheet.AddModifier(StatModifier.Percent(StatType.Attack, 0.25f), this);
            _sheet.AddModifier(StatModifier.Percent(StatType.Attack, 0.25f), this);

            // 100 * (1 + 0.25 + 0.25) = 150, not 100 * 1.25 * 1.25 = 156.25.
            Assert.AreEqual(150d, _sheet.Get(StatType.Attack), 0.01d);
        }

        [Test]
        public void MultiplicativeModifiersCompoundSeparately()
        {
            _sheet.AddModifier(StatModifier.Percent(StatType.Attack, 1.0f), this);
            _sheet.AddModifier(StatModifier.Multiplicative(StatType.Attack, 0.5f), this);

            // 100 * (1 + 1.0) * 1.5
            Assert.AreEqual(300d, _sheet.Get(StatType.Attack), 0.01d);
        }

        [Test]
        public void RemovingBySourceLeavesOtherSourcesIntact()
        {
            var gear = new object();
            var buff = new object();

            _sheet.AddModifier(StatModifier.Flat(StatType.Attack, 40f), gear);
            _sheet.AddModifier(StatModifier.Flat(StatType.Attack, 10f), buff);
            Assert.AreEqual(150d, _sheet.Get(StatType.Attack), 0.01d);

            _sheet.RemoveModifiersFrom(buff);
            Assert.AreEqual(140d, _sheet.Get(StatType.Attack), 0.01d);
            Assert.AreEqual(1, _sheet.ModifierCount);
        }

        [Test]
        public void CapsAreEnforced()
        {
            _sheet.AddModifier(StatModifier.Flat(StatType.Dodge, 5f), this);
            Assert.AreEqual(0.75d, _sheet.Get(StatType.Dodge), 0.001d, "Dodge must cap so nothing becomes untouchable.");

            _sheet.AddModifier(StatModifier.Flat(StatType.DamageReduction, 5f), this);
            Assert.AreEqual(0.85d, _sheet.Get(StatType.DamageReduction), 0.001d);
        }

        [Test]
        public void ChangedEventFiresOnModification()
        {
            int fired = 0;
            _sheet.Changed += () => fired++;

            _sheet.AddModifier(StatModifier.Flat(StatType.Attack, 1f), this);
            _sheet.SetBase(StatType.Defense, 10f);

            Assert.AreEqual(2, fired);
        }

        [Test]
        public void CloneIsIndependent()
        {
            _sheet.AddModifier(StatModifier.Flat(StatType.Attack, 50f), this);
            StatSheet clone = _sheet.Clone();

            Assert.AreEqual(150d, clone.Get(StatType.Attack), 0.01d);

            clone.AddModifier(StatModifier.Flat(StatType.Attack, 100f), this);
            Assert.AreEqual(150d, _sheet.Get(StatType.Attack), 0.01d, "Mutating a clone must not touch the original.");
        }
    }
}
