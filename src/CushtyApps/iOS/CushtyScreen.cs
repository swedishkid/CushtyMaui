using System.Diagnostics;
using CoreAnimation;
using CoreGraphics;
using CushtyUI;
using CushtyUI.Compositing;
using CushtyUI.Graphics.Metal;
using CushtyUI.Imaging;
using CushtyUI.Motion;
using CushtyUI.Platform;
using CushtyUI.Rendering;
using CushtyUI.Text;
using CushtyUI.Text.FreeType;
using Foundation;
using ObjCRuntime;
using UIKit;

namespace CushtyApps;

/// <summary>
/// A view that runs a CushtyUI app: touches and the keyboard go in, and frames are drawn into its Metal layer. It all
/// happens on the main thread, once a screen refresh, and only while something moves or has changed.
/// </summary>
internal sealed class CushtyScreen : UIView, IUIKeyInput, ITextInputHost
{
    private sealed class Clock : AnimationClock
    {
        private static readonly long Start = Stopwatch.GetTimestamp();

        public double Current { get; private set; }

        public override double Now => Current;

        public override double FromStopwatchTimestamp(long timestamp) => Stopwatch.GetElapsedTime(Start, timestamp).TotalSeconds;

        public void Read() => Current = Stopwatch.GetElapsedTime(Start).TotalSeconds;
    }

    private readonly AppBase _app;
    private readonly Clock _clock = new();
    private readonly CommandQueue _queue = new(16384, growable: true);
    private readonly PresentationSnapshot _snapshot = new();
    private readonly GlyphCache _glyphs;
    private readonly ImageCache _images = new();
    private readonly Compositor _compositor;
    private readonly CushtyUI.Scene.Scene _scene = new();
    private readonly UiContext _ui;
    private MetalRenderer? _renderer;
    private CADisplayLink? _link;
    private UITouch? _finger;
    private TouchDrag? _touchDrag;
    private volatile bool _woken = true;
    private bool _dirty = true;
    private bool _started;
    private bool _animating;
    private bool _active = true;
    private int _lastScrollVersion;

    public CushtyScreen(AppBase app, FontLibrary fonts, bool dark)
    {
        _app = app;
        _clock.Read();
        FontRasterizer rasterizer = fonts.CreateRasterizer();
        _glyphs = new GlyphCache(rasterizer);
        _compositor = new Compositor(_glyphs, _images);
        AppWindow window = new(app, new WindowOptions(), null, null) { IsOpen = true, IsActive = true };
        _ui = new UiContext(_queue, _snapshot, _clock)
        {
            Window = window,
            Shaper = fonts.CreateShaper(),
            TextInput = this,
            SystemTheme = dark ? SystemTheme.Dark : SystemTheme.Light,
            ThreadWake = Wake,
        };
        window.Ui = _ui;
        ImageSource.InstallDefaultDecoder();
        ImageSource.Loaded += Wake;
        MultipleTouchEnabled = false;
        ContentScaleFactor = UIScreen.MainScreen.Scale;
    }

    [Export("layerClass")]
    public static Class LayerClass() => new(typeof(CushtyLayer));

    /// <summary>Called with the page's own background whenever it changes, for what is round this view.</summary>
    public Action<UIColor>? BackgroundShown { get; set; }

    private ColorF _background = new(-1, -1, -1);

    // ---- Frames ------------------------------------

    public override void LayoutSubviews()
    {
        base.LayoutSubviews();
        float scale = (float)ContentScaleFactor;
        float width = (float)Bounds.Width, height = (float)Bounds.Height;
        if (width < 1 || height < 1)
        {
            return;
        }

        int pixelWidth = (int)MathF.Round(width * scale), pixelHeight = (int)MathF.Round(height * scale);
        _clock.Read();
        _ui.Width = width;
        _ui.Height = height;
        _ui.Scale = scale;
        _compositor.Apply(CompositorCommand.Viewport(pixelWidth, pixelHeight, scale, _clock.Now));
        if (_renderer == null)
        {
            _renderer = new MetalRenderer(new NativeSurface(NativeSurfaceKind.MetalLayer, 0, Layer.Handle), pixelWidth, pixelHeight);
            _link = CADisplayLink.Create(DrawFrame);
            _link.PreferredFrameRateRange = new CAFrameRateRange { Minimum = 60, Maximum = 120, Preferred = 120 };
            _link.AddToRunLoop(NSRunLoop.Main, NSRunLoopMode.Common);
        }
        else
        {
            _renderer.Resize(pixelWidth, pixelHeight);
        }

        if (_started)
        {
            _app.OnResize(_ui);
            Commit();
        }

        _dirty = true;
    }

    private void DrawFrame()
    {
        if (!_active || _renderer == null)
        {
            return;
        }

        _clock.Read();
        double now = _clock.Now;
        if (!_started)
        {
            _started = true;
            _app.OnStart(_ui);
            Commit();
        }
        else if (now >= _app.NextTimer(_ui))
        {
            _app.OnTimer(_ui);
            Commit();
            if (_finger == null)
            {
                LeavePointer(); // a fling's step
            }
        }

        if (_woken)
        {
            _woken = false;
            _app.OnEventsHandled(_ui);
            Commit();
        }

        if (!_dirty && !_animating)
        {
            return;
        }

        _dirty = false;
        Tick(now);
        bool woken = _snapshot.TakeWakeRequest() | _snapshot.TakeFrameWake();
        if (_compositor.ScrollVersion != _lastScrollVersion || woken)
        {
            // What a page shows can depend on where it is scrolled to: a list's rows do.
            _lastScrollVersion = _compositor.ScrollVersion;
            _snapshot.MarkCaughtUp();
            PlatformEvent moved = new() { Kind = PlatformEventKind.PresentationChanged };
            WindowEvents.Deliver(_app, _ui, in moved);
            _app.OnEventsHandled(_ui);
            Commit();
            Tick(now);
            _animating |= _compositor.ScrollVersion != _lastScrollVersion;
        }

        _compositor.BuildScene(_scene, now);
        FrameStatus status = _renderer.BeginFrame();
        if (status == FrameStatus.DeviceLost)
        {
            _renderer.RecreateDevice();
            _dirty = true;
        }
        else if (status == FrameStatus.Skipped)
        {
            _dirty = true;
        }
        else
        {
            _renderer.EndFrame(_scene, _compositor.Background, _ui.Scale, _glyphs, _images);
        }

        if (_compositor.Background != _background)
        {
            _background = _compositor.Background;
            BackgroundShown?.Invoke(UIColor.FromRGBA(_background.R, _background.G, _background.B, 1f));
        }
    }

    private void Tick(double now)
    {
        _animating = _compositor.Tick(now) || _compositor.IsLooping;
        _compositor.WriteSnapshot(_snapshot, now);
    }

    private void Commit()
    {
        _ui.Commit();
        while (_queue.TryDequeue(out CompositorCommand command))
        {
            _compositor.Apply(in command);
            _dirty = true;
        }
    }

    private void Wake() => _woken = true;

    private void Deliver(PlatformEvent platformEvent)
    {
        if (!_started)
        {
            return;
        }

        _clock.Read();
        WindowEvents.Deliver(_app, _ui, in platformEvent);
        _app.OnEventsHandled(_ui);
        Commit();
        _compositor.WriteSnapshot(_snapshot, _clock.Now);
        _dirty = true;
    }

    /// <summary>The app came to the front, or left it: the system lets nothing be drawn from behind.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        _ui.Window!.IsActive = active;
        Deliver(new PlatformEvent { Kind = active ? PlatformEventKind.Activated : PlatformEventKind.Deactivated });
    }

    public void SetDark(bool dark)
    {
        _ui.SystemTheme = dark ? SystemTheme.Dark : SystemTheme.Light;
        Deliver(new PlatformEvent { Kind = PlatformEventKind.SystemThemeChanged, SystemTheme = _ui.SystemTheme });
    }

    /// <summary>The system is ending the app.</summary>
    public void Close()
    {
        _link?.Invalidate();
        ImageSource.Loaded -= Wake;
        _app.OnClosed(_ui);
        _renderer?.Dispose();
        _renderer = null;
    }

    // ---- Touch: one finger, which makes taps, scrolling and drags (TouchDrag)

    public override void TouchesBegan(NSSet touches, UIEvent? evt)
    {
        if (_finger == null && touches.AnyObject is UITouch touch)
        {
            _finger = touch;
            Send(PlatformEventKind.TouchDown);
        }
    }

    public override void TouchesMoved(NSSet touches, UIEvent? evt)
    {
        if (_finger != null && touches.Contains(_finger))
        {
            Send(PlatformEventKind.TouchMove);
        }
    }

    public override void TouchesEnded(NSSet touches, UIEvent? evt) => Lift(touches, PlatformEventKind.TouchUp);

    public override void TouchesCancelled(NSSet touches, UIEvent? evt) => Lift(touches, PlatformEventKind.TouchCancel);

    private void Lift(NSSet touches, PlatformEventKind kind)
    {
        if (_finger != null && touches.Contains(_finger))
        {
            Send(kind);
            _finger = null;
            LeavePointer();
        }
    }

    // Scrolling by finger, and the fling after it, reach the app as a wheel's at a pointer. With the finger gone that
    // pointer is taken away again, or what is under it would stay lit up.
    private void LeavePointer() => Deliver(new PlatformEvent { Kind = PlatformEventKind.PointerLeave });

    private void Send(PlatformEventKind kind)
    {
        CGPoint point = _finger!.LocationInView(this);
        _touchDrag ??= new TouchDrag(_app, _ui);
        _touchDrag.Take(new PlatformEvent { Kind = kind, X = (float)point.X, Y = (float)point.Y }, Deliver);
    }

    // ---- The keyboard ------------------------------

    private bool _typing;

    public override bool CanBecomeFirstResponder => _typing;

    public bool HasText => true;

    [Export("autocorrectionType")]
    public UITextAutocorrectionType AutocorrectionType { get; set; } = UITextAutocorrectionType.No;

    [Export("autocapitalizationType")]
    public UITextAutocapitalizationType AutocapitalizationType { get; set; } = UITextAutocapitalizationType.None;

    public void InsertText(string text)
    {
        if (text == "\n")
        {
            Press(Keys.Enter);
            return;
        }

        PlatformEvent typed = new() { Kind = PlatformEventKind.TextInput };
        typed.SetText(text);
        Deliver(typed);
    }

    public void DeleteBackward() => Press(Keys.Backspace);

    private void Press(int key)
    {
        Deliver(new PlatformEvent { Kind = PlatformEventKind.KeyDown, Key = key });
        Deliver(new PlatformEvent { Kind = PlatformEventKind.KeyUp, Key = key });
    }

    // Asked for in the middle of a render, and showing the keyboard lays this view out: so after it.
    void ITextInputHost.StartTextInput()
    {
        _typing = true;
        BeginInvokeOnMainThread(() =>
        {
            if (_typing)
            {
                BecomeFirstResponder();
            }
        });
    }

    void ITextInputHost.StopTextInput()
    {
        _typing = false;
        BeginInvokeOnMainThread(() =>
        {
            if (!_typing)
            {
                ResignFirstResponder();
            }
        });
    }

    void ITextInputHost.SetTextInputArea(RectF area, float caretX)
    {
    }

    void ITextInputHost.SetClipboardText(ReadOnlySpan<char> text) => UIPasteboard.General.String = text.ToString();

    int ITextInputHost.GetClipboardText(ref char[] buffer)
    {
        string text = UIPasteboard.General.String ?? "";
        if (buffer.Length < text.Length)
        {
            buffer = new char[text.Length];
        }

        text.CopyTo(buffer);
        return text.Length;
    }

    void ITextInputHost.SetCursor(PointerCursor cursor)
    {
    }
}
