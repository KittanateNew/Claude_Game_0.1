using Game.Core.Simulation;
using Xunit;

namespace Game.Core.Tests;

public class TickManagerTests
{
    [Fact]
    public void Advance_AccumulatesPartialTimeAcrossCalls()
    {
        var tickManager = new TickManager(ticksPerSecond: 20); // 0.05s per tick

        tickManager.Advance(0.03);
        Assert.Equal(0, tickManager.CurrentTick);

        tickManager.Advance(0.03); // 0.06s accumulated -> one tick fires
        Assert.Equal(1, tickManager.CurrentTick);
    }

    [Fact]
    public void Advance_RunsMultipleTicksWhenBehind()
    {
        var tickManager = new TickManager(ticksPerSecond: 20);

        tickManager.Advance(0.5); // half a second = 10 ticks at 20/s

        Assert.Equal(10, tickManager.CurrentTick);
    }

    [Fact]
    public void Ticked_FiresOncePerTick()
    {
        var tickManager = new TickManager(ticksPerSecond: 20);
        var tickedCount = 0;
        tickManager.Ticked += () => tickedCount++;

        tickManager.Advance(0.15); // 3 ticks

        Assert.Equal(3, tickedCount);
    }
}
