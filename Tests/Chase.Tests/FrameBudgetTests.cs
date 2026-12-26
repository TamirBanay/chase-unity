using Xunit;

namespace Chase.Tests
{
    public class FrameBudgetTests
    {
        static FrameBudget After(float seconds, float frame)
        {
            var b = new FrameBudget();
            for (float t = 0f; t < seconds; t += frame) b.Frame(frame);
            return b;
        }

        [Fact] public void A_fast_phone_keeps_the_full_picture() => Assert.Equal(1f, After(60f, 1f / 60f).Scale);

        [Fact] public void A_slow_phone_steps_down_once_per_window() => Assert.Equal(1f - FrameBudget.Step, After(4f, 1f / 30f).Scale, 3);

        [Fact] public void It_never_goes_below_the_smallest_picture() => Assert.Equal(FrameBudget.Smallest, After(120f, 1f / 20f).Scale, 3);

        [Fact] public void Loading_pauses_do_not_count() => Assert.Equal(1f, After(60f, 1f).Scale);
    }
}
