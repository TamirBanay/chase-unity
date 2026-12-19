using Chase;
using Xunit;

namespace Chase.Tests
{
    public class PoliceTacticsTests
    {
        const float C = 20f;

        [Fact]
        public void AChaserGoesForYou()
        {
            PoliceTactics.Goal(CopRole.Chaser, 13f, 7f, 1f, 0f, 0f, 0f, C, out float gx, out float gy);
            Assert.Equal(13f, gx); Assert.Equal(7f, gy);
        }

        [Fact]
        public void AnInterceptorHeadsForTheJunctionAheadOfYou()
        {
            // you're near junction (40, 20) driving east: two blocks ahead is (80, 20)
            PoliceTactics.Goal(CopRole.Interceptor, 43f, 21f, 1f, .1f, 0f, 0f, C, out float gx, out float gy);
            Assert.Equal(40f + PoliceTactics.InterceptCells * C, gx);
            Assert.Equal(20f, gy);
            // driving south
            PoliceTactics.Goal(CopRole.Interceptor, 40f, 20f, 0f, -1f, 0f, 0f, C, out gx, out gy);
            Assert.Equal(40f, gx);
            Assert.Equal(20f - PoliceTactics.InterceptCells * C, gy);
        }

        [Fact]
        public void AFlankerTakesTheParallelStreetOnItsOwnSide()
        {
            // you drive east along y = 20; a police car north of you flanks on y = 40, one south on y = 0
            PoliceTactics.Goal(CopRole.Flanker, 40f, 20f, 1f, 0f, 30f, 70f, C, out float gx, out float gy);
            Assert.Equal(80f, gx); Assert.Equal(40f, gy);
            PoliceTactics.Goal(CopRole.Flanker, 40f, 20f, 1f, 0f, 30f, -30f, C, out gx, out gy);
            Assert.Equal(80f, gx); Assert.Equal(0f, gy);
        }

        [Fact]
        public void AGoalYouHavePassedIsBehind()
        {
            Assert.False(PoliceTactics.Behind(80f, 20f, 40f, 20f, 1f, 0f));
            Assert.True(PoliceTactics.Behind(20f, 20f, 40f, 20f, 1f, 0f));
        }

        [Fact]
        public void RolesComeWithTheWantedLevel()
        {
            Assert.Equal(CopRole.Chaser, PoliceTactics.RoleFor(2, 0));      // no stars: everyone chases
            Assert.Equal(CopRole.Interceptor, PoliceTactics.RoleFor(2, 1));
            Assert.Equal(CopRole.Chaser, PoliceTactics.RoleFor(3, 1));      // no flankers at one star
            Assert.Equal(CopRole.Flanker, PoliceTactics.RoleFor(3, 2));
            int chasers = 0;
            for (int n = 0; n < 12; n++) if (PoliceTactics.RoleFor(n, 3) == CopRole.Chaser) chasers++;
            Assert.True(chasers >= 6); // most still chase
        }
    }
}
