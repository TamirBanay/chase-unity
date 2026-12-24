using System;
using Chase;
using Xunit;
using Xunit.Abstractions;

public class SteeringTests
{
    readonly ITestOutputHelper output;
    public SteeringTests(ITestOutputHelper output) => this.output = output;
    const float Dt = 1f / 60f, SedanTurn = 2.9f;

    static float TurnedDegrees(float holdSeconds)
    {
        var s = new Steering();
        float heading = 0f;
        for (float t = 0f; t < holdSeconds + .3f; t += Dt)
            heading += s.Tick(Dt, t < holdSeconds ? 1f : 0f) * SedanTurn * Steering.TurnScale * Dt;
        return heading * 180f / (float)Math.PI;
    }

    [Fact]
    public void ATapIsANudge() => Assert.InRange(TurnedDegrees(.1f), 2f, 7f); // it used to be 17 degrees

    [Fact]
    public void AHoldTakesACornerInUnderASecond()
    {
        float hold = 0f;
        while (TurnedDegrees(hold) < 90f) hold += .01f;
        output.WriteLine($"90 degrees after {hold:0.00} s");
        Assert.InRange(hold, .6f, .95f);
    }

    [Fact]
    public void LettingGoCentresTheWheelQuickly()
    {
        var s = new Steering();
        for (int i = 0; i < 60; i++) s.Tick(Dt, -1f);
        Assert.Equal(-1f, s.Wheel);
        for (int i = 0; i < 10; i++) s.Tick(Dt, 0f);
        Assert.Equal(0f, s.Wheel);
    }

    [Fact]
    public void ChangingSidesAnswersAtOnce()
    {
        var s = new Steering();
        for (int i = 0; i < 60; i++) s.Tick(Dt, 1f);
        Assert.True(s.Tick(Dt, -1f) < 0f);
    }

    [Fact]
    public void ACarLeftAloneStraightensAlongTheStreetButNotFromADiagonal()
    {
        var s = new Steering();
        float heading = (float)Math.PI / 2f + .25f, diagonal = .7f;
        for (int i = 0; i < 120; i++) { heading += s.Straighten(Dt, heading); diagonal += s.Straighten(Dt, diagonal); }
        Assert.InRange(heading, Math.PI / 2 - .01, Math.PI / 2 + .01);
        Assert.Equal(.7f, diagonal);
    }

    [Fact]
    public void ItNeverStraightensWhileSteering()
    {
        var s = new Steering();
        s.Tick(Dt, 1f);
        Assert.Equal(0f, s.Straighten(Dt, .1f));
    }
}
