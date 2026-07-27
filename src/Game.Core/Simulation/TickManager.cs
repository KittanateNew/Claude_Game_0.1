namespace Game.Core.Simulation;

/// <summary>
/// Advances the simulation at a fixed rate, independent of render frame rate.
/// Presentation calls <see cref="Advance"/> from its own update loop based on
/// elapsed wall-clock time; it never assumes one call equals one render frame.
/// </summary>
public sealed class TickManager
{
    public int TicksPerSecond { get; }
    public long CurrentTick { get; private set; }

    private double _accumulatedSeconds;
    private readonly double _secondsPerTick;

    public event Action? Ticked;

    public TickManager(int ticksPerSecond = 20)
    {
        if (ticksPerSecond <= 0)
            throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));

        TicksPerSecond = ticksPerSecond;
        _secondsPerTick = 1.0 / ticksPerSecond;
    }

    /// <summary>
    /// Feed elapsed wall-clock time; runs zero or more simulation ticks to
    /// catch up. Call this once per render frame from Presentation.
    /// </summary>
    public void Advance(double deltaSeconds)
    {
        _accumulatedSeconds += deltaSeconds;

        while (_accumulatedSeconds >= _secondsPerTick)
        {
            _accumulatedSeconds -= _secondsPerTick;
            CurrentTick++;
            Ticked?.Invoke();
        }
    }
}
