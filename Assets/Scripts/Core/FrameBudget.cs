namespace Chase
{
    /// <summary>
    /// Decides when a phone is too slow for the full picture: after a stretch of frames that misses the target, the 3D picture is
    /// drawn smaller, one step at a time. It never goes back up, so the picture doesn't pump. Plain C#, unit-tested.
    /// </summary>
    public sealed class FrameBudget
    {
        public const float Window = 3f, TooSlow = 1f / 50f, Step = .12f, Smallest = .52f;
        /// <summary>One frame this long is loading or a pause, not a slow phone.</summary>
        public const float Hiccup = .25f;

        public float Scale { get; private set; } = 1f;
        float time;
        int frames;

        /// <summary>Counts a frame. True when the scale has just gone down.</summary>
        public bool Frame(float seconds)
        {
            if (seconds > Hiccup) return false;
            time += seconds;
            frames++;
            if (time < Window) return false;
            bool slow = time / frames > TooSlow && Scale > Smallest;
            time = 0f;
            frames = 0;
            if (slow) Scale = System.Math.Max(Smallest, Scale - Step);
            return slow;
        }
    }
}
