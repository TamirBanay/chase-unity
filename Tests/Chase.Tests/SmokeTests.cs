using Chase;
using Xunit;

namespace Chase.Tests
{
    public class SmokeTests
    {
        [Fact]
        public void OnlyOfferedWhenThePoliceCrowdYou()
        {
            var s = new Smoke();
            Assert.False(s.Offered(Smoke.CopsNeeded - 1));
            Assert.True(s.Offered(Smoke.CopsNeeded));
            Assert.False(s.Use(Smoke.CopsNeeded - 1));
            Assert.False(s.Emitting);
        }

        [Fact]
        public void LaysSmokeThenRecharges()
        {
            var s = new Smoke();
            Assert.True(s.Use(6));
            Assert.True(s.Emitting);
            Assert.False(s.Offered(6)); // not again while it's going or recharging
            Assert.False(s.Use(6));

            s.Tick(Smoke.EmitSeconds + .01f);
            Assert.False(s.Emitting);
            Assert.False(s.Offered(6));

            s.Tick(Smoke.CooldownSeconds);
            Assert.True(s.Offered(6));
        }

        [Fact]
        public void ResetClearsEverything()
        {
            var s = new Smoke();
            s.Use(6);
            s.Reset();
            Assert.False(s.Emitting);
            Assert.True(s.Offered(6));
        }
    }
}
