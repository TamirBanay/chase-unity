using Chase;
using Xunit;

public class ChargeJumpTests
{
    [Fact]
    public void SmashPulsesForWhatIsInThePath()
    {
        Assert.True(Charge.InPath(1f, 0f, 50f, 0f));         // straight ahead
        Assert.True(Charge.InPath(1f, 0f, 50f, 15f));        // ahead, a little to the side
        Assert.False(Charge.InPath(1f, 0f, Charge.SmashRange + 5f, 0f)); // too far
        Assert.False(Charge.InPath(1f, 0f, 10f, 30f));       // off to the side
        Assert.False(Charge.InPath(1f, 0f, -40f, 0f));       // behind
        Assert.False(Charge.InPath(1f, 0f, 0f, 0f));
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
