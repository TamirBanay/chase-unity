using System;
using System.Collections.Generic;

namespace Chase
{
    /// <summary>One police car as Pursuit sees it.</summary>
    public struct PursuitCop
    {
        public float Distance;  // to the player
        public float Closing;   // how fast it is coming nearer, units per second (negative: falling back)
        public bool Pressing;   // it held a pressing slot last frame
        public bool Always;     // the interceptor (boss): always presses and takes no slot
    }

    /// <summary>
    /// Fewer police at you at once, so a late chase reads as a few clear threats instead of a swarm.
    /// 0.2.9 tester feedback: "at some point it is too much: it isn't clear who I am, who is coming at me and from where".
    /// Only a few police "press" (close in and go straight for you); the rest hold back, trailing outside the screen,
    /// and take a slot when a pressing car crashes or falls far behind. How many police there are is unchanged.
    /// Of the pressing police, the one or two about to reach you are marked as threats (a red ring under them).
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class Pursuit
    {
        public const float ReleaseDistance = 48f;  // a pressing car this far behind gives up its slot
        public const float HoldDistance = 34f;     // a holding car keeps about this far away (outside the screen)
        public const float ThreatDistance = 15f;   // a pressing car this near and closing in is a threat
        public const float ThreatClosing = 1.5f;   // ...if it is coming nearer at least this fast
        public const int MaxThreats = 2;

        /// <summary>How many police may press at once: 4, and 5 from four stars.</summary>
        public static int Slots(int stars) => stars >= 4 ? 5 : 4;

        /// <summary>
        /// Which police press this frame. Sticky, so cars don't flip between pressing and holding: a car that pressed
        /// keeps its slot until it is ReleaseDistance away; free slots go to the nearest holding cars.
        /// Returns one flag per car, in the order given.
        /// </summary>
        public static bool[] Assign(IList<PursuitCop> cops, int slots)
        {
            var pressing = new bool[cops.Count];
            var keep = new List<int>();
            var wait = new List<int>();
            for (int i = 0; i < cops.Count; i++)
            {
                if (cops[i].Always) { pressing[i] = true; continue; }
                if (cops[i].Pressing && cops[i].Distance < ReleaseDistance) keep.Add(i); else wait.Add(i);
            }
            keep.Sort((a, b) => cops[a].Distance.CompareTo(cops[b].Distance));
            wait.Sort((a, b) => cops[a].Distance.CompareTo(cops[b].Distance));
            int used = 0;
            foreach (int i in keep) if (used < slots) { pressing[i] = true; used++; }
            foreach (int i in wait) if (used < slots) { pressing[i] = true; used++; }
            return pressing;
        }

        /// <summary>
        /// The pressing police about to reach you: near, coming nearer, at most MaxThreats, nearest first.
        /// Returns one flag per car, in the order given.
        /// </summary>
        public static bool[] Threats(IList<PursuitCop> cops, IList<bool> pressing)
        {
            var flags = new bool[cops.Count];
            var near = new List<int>();
            for (int i = 0; i < cops.Count; i++)
                if (pressing[i] && cops[i].Distance < ThreatDistance && cops[i].Closing >= ThreatClosing) near.Add(i);
            near.Sort((a, b) => cops[a].Distance.CompareTo(cops[b].Distance));
            for (int k = 0; k < near.Count && k < MaxThreats; k++) flags[near[k]] = true;
            return flags;
        }

        /// <summary>The camera pulls back as the wanted level rises so you can see where police come from: +6% per star above one.</summary>
        public static float ViewScale(int stars) => 1f + .06f * Math.Max(0, Math.Min(stars, 5) - 1);
    }
}
