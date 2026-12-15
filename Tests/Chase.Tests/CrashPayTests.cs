using Xunit;

namespace Chase.Tests
{
    public class CrashPayTests
    {
        [Fact]
        public void SingleNearCrashPaysTheBaseReward()
        {
            var p = new CrashPay();
            Assert.Equal(CrashPay.NearReward, p.Crash(5f, 10f));
            Assert.Equal(1, p.Combo);
        }

        [Fact]
        public void FarCrashPaysTheTokenReward()
        {
            var p = new CrashPay();
            Assert.Equal(CrashPay.FarReward, p.Crash(CrashPay.NearDistance + 1f, 10f));
        }

        [Fact]
        public void FarCrashesDoNotBuildTheCombo()
        {
            var p = new CrashPay();
            p.Crash(5f, 10f);
            p.Crash(100f, 10.5f);
            p.Crash(100f, 11f);
            Assert.Equal(1, p.Combo);
            Assert.Equal(CrashPay.NearReward * 2, p.Crash(5f, 11.5f));
        }

        [Fact]
        public void QuickNearCrashesBuildTheComboUpToTheCap()
        {
            var p = new CrashPay();
            int[] expected = { 5, 10, 15, 15, 15 };
            for (int i = 0; i < expected.Length; i++)
                Assert.Equal(expected[i], p.Crash(5f, 10f + i));
            Assert.Equal(CrashPay.MaxCombo, p.Combo);
        }

        [Fact]
        public void ComboEndsAfterTheWindow()
        {
            var p = new CrashPay();
            p.Crash(5f, 10f);
            p.Crash(5f, 11f);
            Assert.Equal(CrashPay.NearReward, p.Crash(5f, 11f + CrashPay.ComboWindow + .1f));
        }

        [Fact]
        public void ResetClearsTheCombo()
        {
            var p = new CrashPay();
            p.Crash(5f, 10f);
            p.Crash(5f, 11f);
            p.Reset();
            Assert.Equal(CrashPay.NearReward, p.Crash(5f, 11.5f));
        }
    }
}
