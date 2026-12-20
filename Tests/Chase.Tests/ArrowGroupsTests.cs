using System;
using System.Collections.Generic;
using Chase;
using Xunit;

namespace Chase.Tests
{
    public class ArrowGroupsTests
    {
        static float Deg(float d) => d * (float)Math.PI / 180f;

        [Fact]
        public void PoliceFromTheSameDirectionShareOneArrow()
        {
            var cops = new List<(float, float, float, bool)>
            {
                (Deg(10), 60f, 9f, false), (Deg(15), 70f, 9f, false), (Deg(5), 80f, 9f, false),
                (Deg(180), 50f, 9f, false),
            };
            var g = ArrowGroups.Group(cops);
            Assert.Equal(2, g.Count);
            Assert.Equal(1, g[0].Count);        // the nearest (from behind) comes first
            Assert.Equal(3, g[1].Count);
            Assert.Equal(60f, g[1].Distance);   // a group's distance is its nearest car
        }

        [Fact]
        public void MergesAcrossTheWrapAround()
        {
            var cops = new List<(float, float, float, bool)> { (Deg(358), 60f, 9f, false), (Deg(4), 70f, 9f, false) };
            Assert.Single(ArrowGroups.Group(cops));
        }

        [Fact]
        public void KeepsOnlyTheNearestGroups()
        {
            var cops = new List<(float, float, float, bool)>();
            for (int i = 0; i < 12; i++) cops.Add((Deg(i * 30), 40f + i * 10f, 9f, false));
            var g = ArrowGroups.Group(cops);
            Assert.Equal(ArrowGroups.MaxArrows, g.Count);
            for (int i = 1; i < g.Count; i++) Assert.True(g[i].Distance >= g[i - 1].Distance);
        }

        [Fact]
        public void MarksFreshAndHeavyGroups()
        {
            var cops = new List<(float, float, float, bool)>
            {
                (Deg(90), 60f, 9f, false), (Deg(95), 90f, .3f, true),
                (Deg(270), 50f, 9f, false),
            };
            var g = ArrowGroups.Group(cops);
            Assert.False(g[0].Fresh);
            Assert.True(g[1].Fresh);
            Assert.True(g[1].Heavy);
        }

        [Fact]
        public void NoPoliceNoArrows() => Assert.Empty(ArrowGroups.Group(new List<(float, float, float, bool)>()));

        [Fact]
        public void AngleBetweenIsTheShortWay()
        {
            Assert.Equal(Deg(20), ArrowGroups.AngleBetween(Deg(350), Deg(10)), 4);
            Assert.Equal((float)Math.PI, ArrowGroups.AngleBetween(0f, (float)Math.PI), 4);
        }
    }
}
