using System.Collections.Generic;
using System.Linq;
using Chase;
using Xunit;

namespace Chase.Tests
{
    public class PursuitTests
    {
        static PursuitCop Cop(float d, bool pressing = false, float closing = 0f, bool always = false) =>
            new PursuitCop { Distance = d, Pressing = pressing, Closing = closing, Always = always };

        [Fact]
        public void FourSlotsThenFiveFromFourStars()
        {
            Assert.Equal(4, Pursuit.Slots(1));
            Assert.Equal(4, Pursuit.Slots(3));
            Assert.Equal(5, Pursuit.Slots(4));
            Assert.Equal(5, Pursuit.Slots(5));
        }

        [Fact]
        public void FewPoliceAllPress()
        {
            var p = Pursuit.Assign(new[] { Cop(40), Cop(10) }, 4);
            Assert.All(p, Assert.True);
        }

        [Fact]
        public void TheNearestTakeTheFreeSlots()
        {
            var cops = new[] { Cop(30), Cop(5), Cop(50), Cop(12), Cop(20), Cop(8) };
            var p = Pursuit.Assign(cops, 4);
            Assert.Equal(new[] { false, true, false, true, true, true }, p);
        }

        [Fact]
        public void APressingCarKeepsItsSlotOverANearerNewcomer()
        {
            // the slot is sticky: no flipping between pressing and holding as distances change
            var cops = new[] { Cop(25, pressing: true), Cop(6) };
            var p = Pursuit.Assign(cops, 1);
            Assert.Equal(new[] { true, false }, p);
        }

        [Fact]
        public void APressingCarFarBehindGivesUpItsSlot()
        {
            var cops = new[] { Cop(Pursuit.ReleaseDistance + 1f, pressing: true), Cop(20) };
            var p = Pursuit.Assign(cops, 1);
            Assert.Equal(new[] { false, true }, p);
        }

        [Fact]
        public void TooManyPressingCarsDropTheFarthest()
        {
            var cops = new[] { Cop(30, true), Cop(10, true), Cop(20, true) };
            var p = Pursuit.Assign(cops, 2);
            Assert.Equal(new[] { false, true, true }, p);
        }

        [Fact]
        public void TheBossAlwaysPressesAndTakesNoSlot()
        {
            var cops = new[] { Cop(60, always: true), Cop(10), Cop(12) };
            var p = Pursuit.Assign(cops, 2);
            Assert.All(p, Assert.True);
        }

        [Fact]
        public void ThreatsAreNearClosingPressingCarsAtMostTwo()
        {
            var cops = new[]
            {
                Cop(5, closing: 5f), Cop(8, closing: 3f), Cop(10, closing: 4f), // three near and closing: the two nearest
                Cop(6, closing: -2f),                                            // near but falling back
                Cop(Pursuit.ThreatDistance + 1f, closing: 9f),                  // closing but far
                Cop(4, closing: 9f),                                             // holding: never a threat
            };
            var pressing = new[] { true, true, true, true, true, false };
            var t = Pursuit.Threats(cops, pressing);
            Assert.Equal(new[] { true, true, false, false, false, false }, t);
        }

        [Fact]
        public void TheViewPullsBackWithStarsUpToFive()
        {
            Assert.Equal(1f, Pursuit.ViewScale(0), 3);
            Assert.Equal(1f, Pursuit.ViewScale(1), 3);
            Assert.Equal(1.24f, Pursuit.ViewScale(5), 3);
            Assert.Equal(1.24f, Pursuit.ViewScale(9), 3);
        }
    }
}
