using Chase;
using Xunit;

public class ChargeJumpTests
{
    static ChargeEvent Hold(Charge c, float seconds, bool held = true)
    {
        var last = ChargeEvent.None;
        for (float t = 0f; t < seconds; t += .05f)
        {
            var e = c.Tick(.05f, held);
            if (e != ChargeEvent.None) last = e;
        }
        return last;
    }

    [Fact]
    public void HoldingFillsTheMeter()
    {
        var c = new Charge();
        Hold(c, Charge.FillSeconds / 2f);
        Assert.True(c.Charging);
        Assert.InRange(c.Level, .4f, .6f);
        Hold(c, Charge.FillSeconds);
        Assert.True(c.Full);
    }

    [Fact]
    public void LettingGoWhenFullBursts()
    {
        var c = new Charge();
        Hold(c, Charge.FillSeconds + .1f);
        Assert.Equal(ChargeEvent.Burst, c.Tick(.05f, false));
        Assert.Equal(Charge.BurstSeconds, c.BurstLeft, 3);
        Assert.False(c.Charging);
        Assert.Equal(0f, c.Level);
    }

    [Fact]
    public void LettingGoEarlyFizzles()
    {
        var c = new Charge();
        Hold(c, Charge.FillSeconds / 2f);
        Assert.Equal(ChargeEvent.Fizzle, c.Tick(.05f, false));
        Assert.Equal(0f, c.BurstLeft);
        Assert.InRange(c.Released, .4f, .6f);
        // no cooldown after a fizzle: you can try again at once
        c.Tick(.05f, true);
        Assert.True(c.Charging);
    }

    [Fact]
    public void NoNewChargeDuringTheRecharge()
    {
        var c = new Charge();
        Hold(c, Charge.FillSeconds + .1f);
        c.Tick(.05f, false);
        Hold(c, 2f);
        Assert.False(c.Charging);
        Hold(c, Charge.BurstSeconds + Charge.CooldownSeconds, false);
        c.Tick(.05f, true);
        Assert.True(c.Charging);
    }

    [Fact]
    public void FillsFastEnoughToReactToARoadblock()
    {
        Assert.True(Charge.FillSeconds <= .5f);
    }

    [Fact]
    public void TheSmashButtonBurstsAtOnceAndLongEnough()
    {
        var c = new Charge();
        Assert.True(c.Ready);
        Assert.True(c.Trigger());
        Assert.Equal(Charge.ButtonBurstSeconds, c.BurstLeft, 3);
        Assert.True(Charge.ButtonBurstSeconds > Charge.BurstSeconds);
        Assert.False(c.Ready);
        Assert.False(c.Trigger()); // not again until it recharges
        Assert.Equal(Charge.ButtonBurstSeconds + Charge.CooldownSeconds, c.CooldownTotal, 3);
        Hold(c, Charge.ButtonBurstSeconds + Charge.CooldownSeconds + .1f, false);
        Assert.True(c.Ready);
        Assert.True(c.Trigger());
    }

    [Fact]
    public void NoSmashButtonWhileCharging()
    {
        var c = new Charge();
        c.Tick(.05f, true);
        Assert.False(c.Ready);
        Assert.False(c.Trigger());
    }

    [Fact]
    public void TheButtonIsOfferedForWhatIsInThePath()
    {
        Assert.True(Charge.InPath(1f, 0f, 50f, 0f));         // straight ahead
        Assert.True(Charge.InPath(1f, 0f, 50f, 15f));        // ahead, a little to the side
        Assert.False(Charge.InPath(1f, 0f, Charge.SmashRange + 5f, 0f)); // too far
        Assert.False(Charge.InPath(1f, 0f, 10f, 30f));       // off to the side
        Assert.False(Charge.InPath(1f, 0f, -40f, 0f));       // behind
        Assert.False(Charge.InPath(1f, 0f, 0f, 0f));
    }

    [Fact]
    public void ResetClearsEverything()
    {
        var c = new Charge();
        Hold(c, Charge.FillSeconds + .1f);
        c.Tick(.05f, false);
        c.Reset();
        Assert.Equal(0f, c.BurstLeft);
        Assert.Equal(0f, c.CooldownLeft);
        Assert.Equal(0f, c.Level);
    }

    [Theory]
    [InlineData(25f, 0f, true)]
    [InlineData(25f, 24f, true)]
    [InlineData(25f, -24f, true)]
    [InlineData(25f, 30f, false)]
    [InlineData(15f, 0f, false)]
    public void JumpNeedsSpeedAndAStraightLine(float speed, float angle, bool takes) =>
        Assert.Equal(takes, Jump.Takes(speed, angle));

    [Fact]
    public void JumpArcStartsAndEndsOnTheRoad()
    {
        Assert.Equal(0f, Jump.HeightAt(0f), 3);
        Assert.Equal(0f, Jump.HeightAt(1f), 3);
        Assert.Equal(Jump.Height, Jump.HeightAt(.5f), 3);
        Assert.Equal(0f, Jump.HeightAt(1.5f), 3); // clamped
    }

    [Fact]
    public void AJumpAtMinimumSpeedClearsARoadblock()
    {
        // the ramp ends ~7.6 m before the junction and the block reaches 8.6 m past it (see GameManager.TryRoadblock)
        float distance = Jump.MinSpeed * Jump.AirSeconds;
        Assert.True(distance > 7.6f + 8.6f + 1.2f, $"only {distance} m");
    }
}
