using Chase;
using Xunit;

namespace Chase.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void ReadyAnyTimeButPulsesOnlyWithPoliceClose()
        {
            var s = new Smoke();
            Assert.True(s.Ready);
            Assert.False(s.Suggested(Smoke.CopsToSuggest - 1));
            Assert.True(s.Suggested(Smoke.CopsToSuggest));
            Assert.True(Smoke.CopsToSuggest <= 2); // it used to need 4, which testers rarely met
        }

        [Fact]
        public void CanBeUsedWithNoPoliceNear()
        {
            var s = new Smoke();
            Assert.True(s.Use());
            Assert.True(s.Emitting);
        }

        [Fact]
        public void LaysSmokeThenRecharges()
        {
            var s = new Smoke();
            Assert.True(s.Use());
            Assert.True(s.Emitting);
            Assert.False(s.Ready); // not again while it's going or recharging
            Assert.False(s.Suggested(6));
            Assert.False(s.Use());

            s.Tick(Smoke.EmitSeconds + .01f);
            Assert.False(s.Emitting);
            Assert.False(s.Ready);
            Assert.True(s.CooldownLeft > 0f && s.CooldownLeft <= Smoke.CooldownSeconds);

            s.Tick(Smoke.CooldownSeconds);
            Assert.True(s.Ready);
        }

        [Fact]
        public void RechargesFasterThanBefore()
        {
            Assert.True(Smoke.CooldownSeconds <= 12f);
        }

        [Fact]
        public void ResetClearsEverything()
        {
            var s = new Smoke();
            s.Use();
            s.Reset();
            Assert.False(s.Emitting);
            Assert.True(s.Ready);
        }
    }
}
