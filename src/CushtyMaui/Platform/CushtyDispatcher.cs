using Microsoft.Maui.Animations;
using Microsoft.Maui.Dispatching;

namespace CushtyMaui.Platform;

/// <summary>
/// MAUI's dispatcher over CushtyUI's app thread. Delays, timers and animations run on the window's clock, so a
/// headless test that advances the clock advances them too.
/// </summary>
internal sealed class CushtyDispatcher : IDispatcher, IDispatcherProvider
{
    private readonly Lock _gate = new();
    private readonly Queue<Action> _early = new();
    private readonly List<Scheduled> _scheduled = [];
    private readonly List<CushtyWindow> _windows = [];
    private int _thread;

    private sealed record Scheduled(double Due, Action Action);

    public IDispatcher GetForCurrentThread() => this;

    public bool IsDispatchRequired => _thread != 0 && Environment.CurrentManagedThreadId != _thread;

    public void Attach(CushtyWindow window)
    {
        lock (_gate)
        {
            _thread = Environment.CurrentManagedThreadId;
            _windows.Add(window);
        }

        while (true)
        {
            Action? action;
            lock (_gate)
            {
                if (!_early.TryDequeue(out action))
                {
                    return;
                }
            }

            Post(window, action);
        }
    }

    public void Detach(CushtyWindow window)
    {
        lock (_gate)
        {
            _windows.Remove(window);
        }
    }

    public bool Dispatch(Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        CushtyWindow? window;
        lock (_gate)
        {
            window = _windows.FirstOrDefault();
            if (window == null)
            {
                _early.Enqueue(action);
                return true;
            }
        }

        Post(window, action);
        return true;
    }

    private static void Post(CushtyWindow window, Action action) =>
        window.Post(Cmd.Of(action, static run => run()));

    public bool DispatchDelayed(TimeSpan delay, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (IsDispatchRequired)
        {
            return Dispatch(() => Schedule(delay, action));
        }

        Schedule(delay, action);
        return true;
    }

    private void Schedule(TimeSpan delay, Action action)
    {
        double now = Now;
        lock (_gate)
        {
            _scheduled.Add(new Scheduled(now + Math.Max(0, delay.TotalSeconds), action));
        }

        Clock?.Invalidate(); // the next render asks for the timer
    }

    public IDispatcherTimer CreateTimer() => new Timer(this);

    /// <summary>The window whose clock and renders drive the timers.</summary>
    private CushtyWindow? Clock
    {
        get
        {
            lock (_gate)
            {
                return _windows.FirstOrDefault();
            }
        }
    }

    public double Now => Clock?.Time ?? 0;

    /// <summary>Whether <paramref name="window"/> is the one that asks for the timers.</summary>
    public bool IsClock(CushtyWindow window) => ReferenceEquals(Clock, window);

    /// <summary>When the first scheduled action is due.</summary>
    public double NextDue
    {
        get
        {
            lock (_gate)
            {
                return _scheduled.Count == 0 ? double.PositiveInfinity : _scheduled.Min(item => item.Due);
            }
        }
    }

    public void RunDue()
    {
        double now = Now + 1e-6;
        Scheduled[] due;
        lock (_gate)
        {
            due = [.. _scheduled.Where(item => item.Due <= now).OrderBy(item => item.Due)];
            _scheduled.RemoveAll(item => item.Due <= now);
        }

        foreach (Scheduled item in due)
        {
            item.Action();
        }
    }

    private sealed class Timer(CushtyDispatcher dispatcher) : IDispatcherTimer
    {
        private int _run; // a stopped timer's pending tick belongs to an earlier run

        public TimeSpan Interval { get; set; }

        public bool IsRepeating { get; set; } = true;

        public bool IsRunning { get; private set; }

        public event EventHandler? Tick;

        public void Start()
        {
            if (IsRunning)
            {
                return;
            }

            IsRunning = true;
            Next(++_run);
        }

        public void Stop()
        {
            IsRunning = false;
            _run++;
        }

        private void Next(int run) => dispatcher.DispatchDelayed(Interval, () =>
        {
            if (!IsRunning || run != _run)
            {
                return;
            }

            if (!IsRepeating)
            {
                IsRunning = false;
            }

            Tick?.Invoke(this, EventArgs.Empty);
            if (IsRunning && run == _run)
            {
                Next(run);
            }
        });
    }
}

/// <summary>Steps MAUI's animations once a frame on the app thread, by the window's clock.</summary>
internal sealed class CushtyAnimationManager(CushtyDispatcher dispatcher) : IAnimationManager
{
    private readonly List<Microsoft.Maui.Animations.Animation> _animations = [];
    private double _last;
    private bool _pending;

    public ITicker Ticker { get; } = new Ticker();

    public double SpeedModifier { get; set; } = 1;

    public bool AutoStartTicker { get; set; } = true;

    public void Add(Microsoft.Maui.Animations.Animation animation)
    {
        if (!_animations.Contains(animation))
        {
            _animations.Add(animation);
        }

        if (!_pending)
        {
            _last = dispatcher.Now;
            Next();
        }
    }

    public void Remove(Microsoft.Maui.Animations.Animation animation) => _animations.Remove(animation);

    private void Next()
    {
        _pending = true;
        dispatcher.DispatchDelayed(TimeSpan.FromSeconds(1.0 / 120), Step);
    }

    private void Step()
    {
        _pending = false;
        double now = dispatcher.Now;
        double elapsed = (now - _last) * 1000 * SpeedModifier; // MAUI's own manager ticks in milliseconds
        _last = now;
        foreach (Microsoft.Maui.Animations.Animation animation in _animations.ToArray())
        {
            if (animation.HasFinished)
            {
                _animations.Remove(animation);
                continue;
            }

            animation.Tick(elapsed);
            if (animation.HasFinished)
            {
                _animations.Remove(animation);
            }
        }

        if (_animations.Count > 0 && !_pending)
        {
            Next();
        }
    }
}
