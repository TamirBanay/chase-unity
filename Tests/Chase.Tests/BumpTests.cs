using System;
using Xunit;

namespace Chase.Tests
{
    public class BumpTests
    {
        static (float x, float y) At(float degrees)
        {
            double r = degrees * Math.PI / 180.0;
            return ((float)Math.Cos(r) * 2.4f, (float)Math.Sin(r) * 2.4f);
        }

        static BumpKind Facing0(float degrees)
        {
            var (x, y) = At(degrees);
            return Bump.Classify(1f, 0f, x, y); // player faces +x
        }

        [Fact]
        public void PoliceStraightAheadIsHeadOn()
        {
            Assert.Equal(BumpKind.HeadOn, Facing0(0f));
            Assert.Equal(BumpKind.HeadOn, Facing0(30f));
            Assert.Equal(BumpKind.HeadOn, Facing0(-30f));
            Assert.Equal(BumpKind.HeadOn, Facing0(Bump.HeadOnHalfAngle - 1f));
        }

        [Fact]
        public void PoliceBesideIsSide()
        {
            Assert.Equal(BumpKind.Side, Facing0(90f));
            Assert.Equal(BumpKind.Side, Facing0(-90f));
            Assert.Equal(BumpKind.Side, Facing0(Bump.HeadOnHalfAngle + 1f));
            Assert.Equal(BumpKind.Side, Facing0(-(180f - Bump.RearHalfAngle) + 1f));
        }

        [Fact]
        public void PoliceBehindIsRear()
        {
            Assert.Equal(BumpKind.Rear, Facing0(180f));
            Assert.Equal(BumpKind.Rear, Facing0(150f));
            Assert.Equal(BumpKind.Rear, Facing0(-150f));
        }

        [Fact]
        public void WorksForAnyHeadingAndDirectionLength()
        {
            // facing "up" (+y) with an unnormalised direction; the police car is ahead and a little right
            Assert.Equal(BumpKind.HeadOn, Bump.Classify(0f, 25f, .5f, 2f));
            Assert.Equal(BumpKind.Rear, Bump.Classify(0f, 25f, .3f, -2f));
            Assert.Equal(BumpKind.Side, Bump.Classify(0f, 25f, 2f, 0f));
        }

        [Fact]
        public void OnTopOfEachOtherGivesNoCredit()
        {
            Assert.Equal(BumpKind.Side, Bump.Classify(1f, 0f, 0f, 0f));
            Assert.Equal(BumpKind.Side, Bump.Classify(0f, 0f, 1f, 0f));
        }

        [Fact]
        public void PenaltyNeverTakesMoreThanThePlayerHas()
        {
            Assert.Equal(Bump.SideRearPenalty, Bump.Penalty(500));
            Assert.Equal(3, Bump.Penalty(3));
            Assert.Equal(0, Bump.Penalty(0));
            Assert.Equal(0, Bump.Penalty(-5));
        }

        [Fact]
        public void HeadOnPaysMoreThanAnOrdinaryCrash()
        {
            Assert.True(Bump.HeadOnReward > CrashPay.NearReward);
        }
    }
}
