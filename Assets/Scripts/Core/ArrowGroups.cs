using System;
using System.Collections.Generic;

namespace Chase
{
    /// <summary>One police arrow at the screen edge: the direction it points, how many police it stands for and how near the nearest is.</summary>
    public struct ArrowGroup
    {
        public float Angle;     // radians, the direction of the nearest police car in the group
        public float Distance;  // to the nearest police car in the group
        public int Count;       // police cars this arrow stands for
        public bool Fresh;      // one of them has only just arrived
        public bool Heavy;      // a SWAT van or the interceptor is among them
    }

    /// <summary>
    /// Off-screen police shown as a few clear arrows instead of a fan of overlapping ones.
    /// 0.2.9 tester feedback: "at some point it is too much: it isn't clear who I am, who is coming at me and from where".
    /// Police in nearly the same direction share one arrow with a count ("x3"), the nearest groups come first, and a
    /// group with a car that has just arrived is marked fresh so its arrow can blink.
    /// Plain C# with no Unity types, so it is unit-tested (Tests/Chase.Tests).
    /// </summary>
    public static class ArrowGroups
    {
        public const float MergeRadians = 24f * (float)Math.PI / 180f; // police within this angle of a group's nearest car join it (16 left the arrows for police behind you bunched up)
        public const int MaxArrows = 5;                                // at most this many police arrows on screen
        public const float FreshSeconds = 1.6f;                        // a police car counts as just arrived for this long

        /// <summary>
        /// Groups off-screen police by direction. Each item is (angle in radians, distance, seconds since it arrived, heavy).
        /// Returns at most 'max' groups, nearest first.
        /// </summary>
        public static List<ArrowGroup> Group(IList<(float angle, float distance, float age, bool heavy)> cops, int max = MaxArrows)
        {
            var sorted = new List<(float angle, float distance, float age, bool heavy)>(cops);
            sorted.Sort((a, b) => a.distance.CompareTo(b.distance));

            var groups = new List<ArrowGroup>();
            foreach (var c in sorted)
            {
                int join = -1;
                for (int g = 0; g < groups.Count; g++)
                    if (AngleBetween(groups[g].Angle, c.angle) <= MergeRadians) { join = g; break; }

                if (join < 0)
                {
                    groups.Add(new ArrowGroup { Angle = c.angle, Distance = c.distance, Count = 1, Fresh = c.age < FreshSeconds, Heavy = c.heavy });
                    continue;
                }
                var grp = groups[join];
                grp.Count++;
                grp.Fresh |= c.age < FreshSeconds;
                grp.Heavy |= c.heavy;
                groups[join] = grp;
            }
            if (groups.Count > max) groups.RemoveRange(max, groups.Count - max);
            return groups;
        }

        /// <summary>The smaller angle between two directions, 0 to pi.</summary>
        public static float AngleBetween(float a, float b)
        {
            float d = Math.Abs(a - b) % (2f * (float)Math.PI);
            return d > Math.PI ? 2f * (float)Math.PI - d : d;
        }
    }
}
