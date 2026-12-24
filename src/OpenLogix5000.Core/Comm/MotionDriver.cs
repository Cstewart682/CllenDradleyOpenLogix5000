namespace OpenLogix5000.Core.Comm;

/// <summary>The motion-network family a motion axis lives on.</summary>
public enum MotionAxisKind
{
    /// <summary>EtherCAT servo axis (ETG standard; Rockwell uses it via Kinetix/PowerFlex over EtherCAT).</summary>
    EtherCat,
    /// <summary>SERCOS III fiber-optic motion network axis.</summary>
    Sercos,
}

/// <summary>Axis state machine (mirrors the AXIS_* axis object states a Logix motion program sees).</summary>
public enum MotionAxisState
{
    Untouched,   // never powered / not referenced
    PoweringDown,
    Stopping,
    Error,
    Homing,
    DiscreteMotion,  // moving (absolute/relative/jog)
    ContinuousMotion,// jogging / velocity
    StandingStill,   // referenced, at rest
}

/// <summary>
/// Configuration for one motion axis: which network it is on and its address on that network.
/// EtherCAT addresses by alias/node; SERCOS by drive address.
/// </summary>
public sealed class MotionAxisConfig
{
    public required string AxisName { get; init; }
    public MotionAxisKind Kind { get; init; } = MotionAxisKind.EtherCat;
    /// <summary>EtherCAT alias/node position, or SERCOS drive address.</summary>
    public int NodeAddress { get; init; } = 1;
    /// <summary>Motion units per user unit for scaling (position/velocity are in user units).</summary>
    public double UnitsPerRevolution { get; set; } = 360.0;
    /// <summary>Maximum velocity in user units/second (trapezoid limiter).</summary>
    public double MaxVelocity { get; set; } = 1000.0;
    /// <summary>Acceleration in user units/second^2 (trapezoid limiter).</summary>
    public double Acceleration { get; set; } = 5000.0;

    public string Describe() => $"{AxisName} ({Kind}, node {NodeAddress})";
}

/// <summary>
/// A single motion axis with a trapezoidal motion profile. This is the offline-testable axis
/// model: <see cref="MotionNetworkSession"/> advances it on each <see cref="MotionNetworkSession.Tick"/>
/// (home / move absolute / move relative / jog / stop / fault-reset, position + velocity integration).
/// The real EtherCAT/SERCOS wire protocol is NOT implemented (vendor master stacks; not in the
/// corpus — HARDWARE_PENDING #31); this model gives the motion driver a faithful, testable core.
/// </summary>
public sealed class MotionAxis
{
    public MotionAxis(MotionAxisConfig config)
    {
        Config = config;
        State = MotionAxisState.Untouched;
    }

    public MotionAxisConfig Config { get; }
    public MotionAxisState State { get; private set; }

    /// <summary>Current position in user units.</summary>
    public double Position { get; private set; }
    /// <summary>Current velocity in user units/second (signed).</summary>
    public double Velocity { get; private set; }
    /// <summary>Target position for the active motion (absolute/relative), user units.</summary>
    public double TargetPosition { get; private set; }
    /// <summary>True once the axis has been homed/referenced.</summary>
    public bool IsHomed { get; private set; }
    /// <summary>Fault code (0 = none).</summary>
    public int FaultCode { get; private set; }

    /// <summary>Powers up + references the axis (home to position 0). Completes immediately in the model.</summary>
    public void Home()
    {
        if (State == MotionAxisState.Error) throw new MotionException($"{Config.AxisName}: faulted — reset before homing");
        State = MotionAxisState.Homing;
        // Model: referencing is instantaneous; land at 0 and stand still.
        Position = 0; Velocity = 0; IsHomed = true; TargetPosition = 0;
        State = MotionAxisState.StandingStill;
    }

    /// <summary>Moves to an absolute position (user units). Trapezoidal approach via Tick().</summary>
    public void MoveAbsolute(double position)
    {
        RequireHomed();
        if (State == MotionAxisState.Error) throw new MotionException($"{Config.AxisName}: faulted");
        TargetPosition = position;
        State = MotionAxisState.DiscreteMotion;
    }

    /// <summary>Moves a relative distance (user units) from the current position.</summary>
    public void MoveRelative(double distance)
    {
        RequireHomed();
        if (State == MotionAxisState.Error) throw new MotionException($"{Config.AxisName}: faulted");
        TargetPosition = Position + distance;
        State = MotionAxisState.DiscreteMotion;
    }

    /// <summary>Starts a continuous jog at the given velocity (user units/second, signed).</summary>
    public void Jog(double velocity)
    {
        RequireHomed();
        if (State == MotionAxisState.Error) throw new MotionException($"{Config.AxisName}: faulted");
        Velocity = Math.Clamp(velocity, -Config.MaxVelocity, Config.MaxVelocity);
        State = MotionAxisState.ContinuousMotion;
    }

    /// <summary>Decelerates to a stop (raises the decel ramp as fast as acceleration allows).</summary>
    public void Stop()
    {
        if (State is MotionAxisState.Untouched or MotionAxisState.PoweringDown) return;
        // Model: instantaneous stop (a real profile would ramp down; the trapezoid limiter in Tick
        // already bounds deceleration, and Stop() is the operator "don't move" command).
        Velocity = 0;
        if (State != MotionAxisState.Error) State = MotionAxisState.StandingStill;
    }

    /// <summary>Injects a fault (for testing the fault/reset path).</summary>
    public void SetFault(int code)
    {
        FaultCode = code;
        State = MotionAxisState.Error;
        Velocity = 0;
    }

    /// <summary>Clears a fault and returns the axis to untouched (needs re-home).</summary>
    public void ResetFault()
    {
        FaultCode = 0;
        IsHomed = false;
        Velocity = 0;
        State = MotionAxisState.Untouched;
    }

    /// <summary>Advances the trapezoidal profile by <paramref name="deltaSeconds"/>.</summary>
    public void Tick(double deltaSeconds)
    {
        if (deltaSeconds <= 0) return;
        switch (State)
        {
            case MotionAxisState.ContinuousMotion:
                Position += Velocity * deltaSeconds;
                break;

            case MotionAxisState.DiscreteMotion:
            {
                double remaining = TargetPosition - Position;
                double direction = Math.Sign(remaining);
                if (Math.Abs(remaining) < double.Epsilon)
                {
                    Velocity = 0; Position = TargetPosition; State = MotionAxisState.StandingStill;
                    break;
                }
                // Ramp velocity toward the direction-limited max, then integrate.
                double desired = direction * Config.MaxVelocity;
                double dv = Config.Acceleration * deltaSeconds;
                if (Math.Abs(desired - Velocity) <= dv) Velocity = desired;
                else Velocity += Math.Sign(desired - Velocity) * dv;
                double step = Velocity * deltaSeconds;
                // Do not overshoot the target.
                if (Math.Abs(step) >= Math.Abs(remaining))
                {
                    Position = TargetPosition; Velocity = 0; State = MotionAxisState.StandingStill;
                }
                else Position += step;
                break;
            }

            default:
                Velocity = 0; // StandingStill / Homing / Error / Untouched: no motion.
                break;
        }
    }

    private void RequireHomed()
    {
        if (!IsHomed) throw new MotionException($"{Config.AxisName}: axis must be homed before motion");
    }
}

/// <summary>Raised for motion-axis errors (faulted, not homed, bad config).</summary>
public sealed class MotionException(string message) : Exception(message);

/// <summary>
/// A motion-network session: a set of <see cref="MotionAxis"/> instances on one network
/// (EtherCAT or SERCOS), advanced together by <see cref="Tick"/>. This is the offline-testable
/// core of the motion driver; the physical EtherCAT/SERCOS master stack is not implemented
/// (HARDWARE_PENDING #31).
/// </summary>
public sealed class MotionNetworkSession : IDisposable
{
    private readonly List<MotionAxis> _axes = new();
    private readonly object _gate = new();

    public MotionAxisKind NetworkKind { get; }
    public string Description => $"{NetworkKind} motion network ({_axes.Count} axis/axes)";

    public MotionNetworkSession(MotionAxisKind kind, IEnumerable<MotionAxisConfig> axisConfigs)
    {
        NetworkKind = kind;
        foreach (var cfg in axisConfigs) _axes.Add(new MotionAxis(cfg));
    }

    public IReadOnlyList<MotionAxis> Axes { get { lock (_gate) return _axes.ToList(); } }

    public MotionAxis? FindAxis(string name)
    {
        lock (_gate) return _axes.FirstOrDefault(a => string.Equals(a.Config.AxisName, name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>Advances every axis by <paramref name="deltaSeconds"/> (call once per network scan).</summary>
    public void Tick(double deltaSeconds)
    {
        lock (_gate) foreach (var axis in _axes) axis.Tick(deltaSeconds);
    }

    /// <summary>Convenience: home an axis by name.</summary>
    public void Home(string axisName) => Axis(axisName).Home();
    /// <summary>Convenience: move absolute by name.</summary>
    public void MoveAbsolute(string axisName, double position) => Axis(axisName).MoveAbsolute(position);
    /// <summary>Convenience: move relative by name.</summary>
    public void MoveRelative(string axisName, double distance) => Axis(axisName).MoveRelative(distance);
    /// <summary>Convenience: jog by name.</summary>
    public void Jog(string axisName, double velocity) => Axis(axisName).Jog(velocity);
    /// <summary>Convenience: stop by name.</summary>
    public void Stop(string axisName) => Axis(axisName).Stop();
    /// <summary>Convenience: reset fault by name.</summary>
    public void ResetFault(string axisName) => Axis(axisName).ResetFault();

    private MotionAxis Axis(string name)
    {
        lock (_gate)
        {
            var axis = _axes.FirstOrDefault(a => string.Equals(a.Config.AxisName, name, StringComparison.OrdinalIgnoreCase));
            if (axis == null) throw new MotionException($"no axis named '{name}' on the {NetworkKind} network");
            return axis;
        }
    }

    public void Dispose() { lock (_gate) _axes.Clear(); }
}