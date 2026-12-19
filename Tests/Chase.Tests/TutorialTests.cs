using Xunit;

namespace Chase.Tests
{
    public class TutorialTests
    {
        static Tutorial Started()
        {
            var t = new Tutorial();
            t.Start();
            return t;
        }

        static void Run(Tutorial t, float seconds, float steer = 0f)
        {
            for (float s = 0f; s < seconds - 1e-4f; s += .1f) t.Tick(.1f, steer);
        }

        [Fact]
        public void IsOffUntilStarted()
        {
            var t = new Tutorial();
            Assert.False(t.Active);
            Assert.False(t.HoldsPolice);
        }

        [Fact]
        public void StartsAtSteerAndHoldsThePolice()
        {
            var t = Started();
            Assert.Equal(TutorialStage.Steer, t.Stage);
            Assert.Equal(1, t.Number);
            Assert.True(t.HoldsPolice);
        }

        [Fact]
        public void SteeringBothWaysMovesOnAfterTheMinimumTime()
        {
            var t = Started();
            Run(t, .5f, -1f);
            Run(t, .5f, 1f);
            Assert.Equal(TutorialStage.Steer, t.Stage); // both ways, but not 2 seconds yet
            Run(t, 1.1f);
            Assert.Equal(TutorialStage.Rob, t.Stage);
            Assert.Equal(2, t.Number);
        }

        [Fact]
        public void SteeringOneWayOnlyMovesOnAtTheTimeout()
        {
            var t = Started();
            Run(t, Tutorial.SteerMaxSeconds - .5f, 1f);
            Assert.Equal(TutorialStage.Steer, t.Stage);
            Run(t, .6f, 1f);
            Assert.Equal(TutorialStage.Rob, t.Stage);
        }

        [Fact]
        public void RobThenDepositThenPoliceThenPowerThenWaysOutThenDone()
        {
            var t = Started();
            Run(t, Tutorial.SteerMaxSeconds + .1f);
            Assert.True(t.Grabbed());
            Assert.Equal(TutorialStage.Deposit, t.Stage);
            Assert.Equal(3, t.Number);
            Assert.True(t.HoldsPolice);

            Assert.True(t.Delivered());
            Assert.Equal(TutorialStage.Police, t.Stage);
            Assert.False(t.HoldsPolice); // the chase starts after the first win
            Assert.True(t.Active);

            Run(t, Tutorial.PoliceSeconds + .1f);
            Assert.Equal(TutorialStage.Power, t.Stage);
            Assert.Equal(4, t.Number);
            Assert.True(t.BoughtPower());
            Assert.Equal(TutorialStage.Escape, t.Stage);
            Assert.Equal(0, t.Number);
            Assert.False(t.BoughtPower());

            Run(t, Tutorial.EscapeSeconds + .1f);
            Assert.Equal(TutorialStage.Done, t.Stage);
            Assert.False(t.Active);
        }

        [Fact]
        public void ThePowerStepMovesOnByItself()
        {
            var t = Started();
            t.Grabbed(); t.Delivered();
            Run(t, Tutorial.PoliceSeconds + .1f);
            Assert.Equal(TutorialStage.Power, t.Stage);
            Run(t, Tutorial.PowerMaxSeconds + .1f);
            Assert.Equal(TutorialStage.Escape, t.Stage);
        }

        [Fact]
        public void HasFourSteps()
        {
            Assert.Equal(4, Tutorial.Stages);
            Assert.True(Tutorial.Version >= 7); // testers who saw the old tutorial (with the charge step) see the new one once
        }

        [Fact]
        public void AGrabDuringTheSteerStageStillCounts()
        {
            var t = Started();
            Assert.True(t.Grabbed());
            Assert.Equal(TutorialStage.Deposit, t.Stage);
        }

        [Fact]
        public void EventsAfterTheTutorialChangeNothing()
        {
            var t = Started();
            t.Skip();
            Assert.False(t.Active);
            Assert.False(t.Grabbed());
            Assert.False(t.Delivered());
            Assert.False(t.Tick(1f, 1f));
            Assert.Equal(TutorialStage.Done, t.Stage);
        }

        [Fact]
        public void SkipEndsItAtOnce()
        {
            var t = Started();
            Run(t, 1f);
            t.Skip();
            Assert.Equal(TutorialStage.Done, t.Stage);
            Assert.False(t.HoldsPolice);
        }
    }
}
