using NUnit.Framework;

namespace RebelKaijus.ContentUpdates.Tests
{
    public class ContentUpdateSystemTests
    {
        private class TestData
        {
            public int Value;
        }

        [Test]
        public void Mutate_AppliesChange_AndRaisesChanged()
        {
            var system = new ContentUpdateSystem<TestData>();
            TestData changedWith = null;
            system.Changed += d => changedWith = d;

            system.Mutate(d => d.Value = 3);

            Assert.AreEqual(3, system.Data.Value);
            Assert.AreSame(system.Data, changedWith);
        }

        [Test]
        public void Reset_RebuildsData_AndRaisesChanged()
        {
            var system = new ContentUpdateSystem<TestData>();
            system.Mutate(d => d.Value = 5);

            int changedCount = 0;
            system.Changed += _ => changedCount++;

            system.Reset();

            Assert.AreEqual(0, system.Data.Value);
            Assert.AreEqual(1, changedCount);
        }

        [Test]
        public void SetData_ReplacesData_AndRaisesChanged()
        {
            var system = new ContentUpdateSystem<TestData>();
            var replacement = new TestData { Value = 99 };
            TestData changedWith = null;
            system.Changed += d => changedWith = d;

            system.SetData(replacement);

            Assert.AreSame(replacement, system.Data);
            Assert.AreSame(replacement, changedWith);
        }
    }
}
