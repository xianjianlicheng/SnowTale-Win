using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm : Form
{
    private readonly record struct FlakeLayer(float MinSize, float MaxSize, float MinSpeed, float MaxSpeed,
        float MinAlpha, float MaxAlpha, float MinSway, float MaxSway, float WindFactor);
    private static readonly FlakeLayer[] Layers =
    [
        new(2.0f, 3.3f, 24, 40, .36f, .56f, 5, 10, .5f),
        new(3.4f, 5.2f, 44, 70, .65f, .85f, 9, 16, .85f),
        new(5.2f, 8.2f, 75, 115, .88f, 1, 14, 24, 1.15f)
    ];

    private sealed class Flake(Random random, int width, int height, double sizeScale)
    {
        private static float Between(Random random, float min, float max) => min + (float)random.NextDouble() * (max - min);
        public int Layer = random.Next(3);
        public float X = random.Next(width);
        public float Y = random.Next(height);
        public float Radius = 1;
        public float VisualRadius = 1;
        public float Speed = 1;
        public float Phase = (float)(random.NextDouble() * Math.PI * 2);
        public float Drift = Between(random, 0.6f, 1.8f);
        public float Sway = 1;
        public float WindFactor = 1;
        public float BaseAlpha = 1;
        public float SizeScale = (float)sizeScale;
        public float TwinklePhase = (float)(random.NextDouble() * 6.28);
        public bool Settled;
        public IntPtr Surface;

        public void Randomize(Random random)
        {
            var layer = Layers[Layer];
            Radius = Between(random, layer.MinSize, layer.MaxSize) * SizeScale * 0.5f;
            VisualRadius = Radius;
            Speed = Between(random, layer.MinSpeed, layer.MaxSpeed);
            BaseAlpha = Between(random, layer.MinAlpha, layer.MaxAlpha);
            Sway = Between(random, layer.MinSway, layer.MaxSway);
            WindFactor = layer.WindFactor;
        }
    }

    private sealed class WindowSurface(IntPtr handle, Rectangle bounds, int columns)
    {
        public IntPtr Handle = handle;
        public Rectangle Bounds = bounds;
        public float[] Depth = new float[Math.Max(1, columns)];
        public bool[] Visible = Enumerable.Repeat(true, Math.Max(1, columns)).ToArray();
    }

    private sealed class SnowProp
    {
        public float X;
        public float Y;
        public float Radius;
        public float Velocity;
        public float VX;
        public IntPtr Support;
        public float SupportX;
        public bool Snowman;
        public SnowProp? Below;
        public bool Falling;
        public float RollAngle=(float)(Random.Shared.NextDouble()*Math.PI*2);
        public float DropY;
        public Pet? Shooter;
        public bool BurstOnLand;
    }

    private const int AbmGetTaskbarPos = 0x00000005;
    private const int AbmGetState = 0x00000004;
    private const int AbsAutoHide = 0x1;

    [StructLayout(LayoutKind.Sequential)]
    private struct AppBarData
    {
        public int Size;
        public IntPtr Hwnd;
        public uint CallbackMessage;
        public uint Edge;
        public NativeRect Rect;
        public IntPtr Param;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint processId);
    [DllImport("user32.dll", SetLastError = true)] private static extern bool GetWindowRect(IntPtr hwnd, out NativeRect rect);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attribute, out int value, int size);

    [DllImport("shell32.dll", SetLastError = true)]
    private static extern UIntPtr SHAppBarMessage(uint message, ref AppBarData data);

    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;
    private const int WsExLayered = 0x00080000;
    private readonly Screen _screen;
    private readonly SnowSettings _settings;
    private readonly System.Windows.Forms.Timer _timer;
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();
    private readonly List<Flake> _flakes = [];
    private readonly float[] _snowDepth;
    private readonly Dictionary<IntPtr, WindowSurface> _windowSurfaces = [];
    private readonly List<SnowProp> _props = [];
    private readonly int _columnWidth = 8;
    private int _taskbarTop;
    private double _previousTime;
    private double _nextWindowRefresh;


    public SnowOverlayForm(Screen screen, SnowSettings settings)
    {
        _screen = screen;
        _settings = settings;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        Bounds = screen.Bounds;
        TopMost = true;
        BackColor = Color.Black;
        DoubleBuffered = true;
        _snowDepth = new float[Math.Max(1, (screen.Bounds.Width + _columnWidth - 1) / _columnWidth)];
        _taskbarTop = FindTaskbarTop();
        _timer = new System.Windows.Forms.Timer { Interval = settings.LowPower ? 33 : 16 };
        _timer.Tick += (_, _) => Advance();
        ResetFlakes();
        if (settings.Enabled) _timer.Start();
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WsExTransparent | WsExToolWindow | WsExNoActivate | WsExLayered;
            return cp;
        }
    }

    public void ApplySettings()
    {
        _timer.Interval = _settings.LowPower ? 33 : 16;
        if (_settings.Enabled && !Suspended) _timer.Start(); else { _timer.Stop();CancelInteraction(); }
        _previousTime = _clock.Elapsed.TotalSeconds;
        ResetFlakes();
        SyncPets();
        if (!_settings.SnowOnWindows)foreach(var id in _windowSurfaces.Keys.ToArray())RemoveSurface(id);
        if (!_settings.SnowballsEnabled){ _props.Clear();_cannons.Clear();CancelInteraction(); }
        Present();
    }

    private void ResetFlakes()
    {
        if (!_settings.Enabled) return;
        var totalArea = Screen.AllScreens.Sum(s => (double)s.Bounds.Width * s.Bounds.Height);
        var share = Math.Max(1, (int)Math.Round((_settings.LowPower ? Math.Min(140, _settings.FlakeCount) : _settings.FlakeCount) * Bounds.Width * (double)Bounds.Height / totalArea));
        if(_flakes.Count>share)_flakes.RemoveRange(share,_flakes.Count-share);
        foreach(var existing in _flakes)
        {
            var scale=(float)(_settings.FlakeSize/3.0);
            if(Math.Abs(existing.SizeScale-scale)>.001f){existing.SizeScale=scale;existing.Randomize(_random);}
        }
        for (var i = _flakes.Count; i < share; i++)
        {
            var flake = new Flake(_random, Math.Max(1, ClientSize.Width), Math.Max(1, ClientSize.Height), _settings.FlakeSize / 3.0);
            flake.Randomize(_random);
            _flakes.Add(flake);
        }
    }

    private void Advance()
    {
        if(IsDisposed || Disposing)return;
        var now = _clock.Elapsed.TotalSeconds;
        var dt = (float)Math.Clamp(now - _previousTime, 0, 0.05);
        _previousTime = now;
        var width = Math.Max(1, ClientSize.Width);
        var height = Math.Max(1, ClientSize.Height);
        var gust = (float)((14 * Math.Sin(now * .11) + 9 * Math.Sin(now * .37 + 1.3) + 6 * Math.Sin(now * .9 + .4)) * (_settings.LowPower ? .65 : 1));
        if (now >= _nextWindowRefresh) { RefreshWindows(); _fullscreenHidden = _settings.HideOnFullscreen && DesktopNative.IsFullscreen(_screen); _nextWindowRefresh = now + .1; }
        if (_fullscreenHidden || Suspended) { _timer.Interval=250;CancelInteraction();DesktopNative.ClickThrough(Handle,true);Present(); return; }
        _timer.Interval=_settings.LowPower?33:16;
        UpdateAtmosphere(now, dt);
        UpdateFestive(now, dt);
        UpdateInteraction(dt);
        UpdateProps(now, dt, width, height);
        StepFallingSnow(dt);
        foreach (var flake in _flakes)
        {
            var snowBase = Ground;
            if (!flake.Settled)
            {
                var prevY = flake.Y;
                flake.Y += flake.Speed * dt;
                flake.X += (float)((_settings.Wind * 1.25 + gust) * flake.WindFactor * dt)
                    + MathF.Sin((float)now * flake.Drift + flake.Phase) * flake.Sway * dt;
                if (TryLandOnWindow(flake, prevY)) continue;
                if (prevY + flake.Radius < snowBase - GetSnowDepth(flake.X) && flake.Y + flake.Radius >= snowBase - GetSnowDepth(flake.X))
                {
                    flake.Y = snowBase - GetSnowDepth(flake.X) - flake.Radius;
                    flake.Settled = true;
                    AddSnow(flake.X, flake.Radius);
                }
                if (flake.Y > height + 8)
                {
                    flake.Y = -8;
                    flake.X = _random.Next(width);
                    flake.Randomize(_random);
                }
                if (flake.X < -8) flake.X = width + 8;
                else if (flake.X > width + 8) flake.X = -8;
            }
            else
            {
                flake.Settled = false;
                flake.Surface = IntPtr.Zero;
                flake.Y = -8;
                flake.X = _random.Next(width);
                flake.Randomize(_random);
            }
            var descent = Math.Clamp(flake.Y / Math.Max(1, height) / .75f, 0, 1);
            flake.VisualRadius = flake.Radius * (.45f + .55f * descent);
        }
        _taskbarTop = FindTaskbarTop();
        Present();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!_settings.Enabled || _fullscreenHidden || Suspended) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        foreach (var flake in _flakes)
        {
            var twinkle = flake.Layer == 2 ? .62f + .38f * MathF.Sin((float)_clock.Elapsed.TotalSeconds * 4.2f + flake.TwinklePhase) : 1f;
            var alpha = Math.Clamp(flake.BaseAlpha * twinkle * 255, 0, 255);
            var r = Math.Max(.7f, flake.VisualRadius);
            for (var ring = 4; ring >= 1; ring--)
            {
                var diameter = r * 4 * ring / 4f;
                var color = ring switch
                {
                    4 => Color.FromArgb((int)(alpha * .05f), 255, 255, 255),
                    3 => Color.FromArgb((int)(alpha * .13f), 255, 255, 255),
                    2 => Color.FromArgb((int)(alpha * .38f), 255, 255, 255),
                    _ => Color.FromArgb((int)alpha, 255, 255, 255)
                };
                using var brush = new SolidBrush(color);
                e.Graphics.FillEllipse(brush, flake.X - diameter / 2, flake.Y - diameter / 2, diameter, diameter);
            }
            if (flake.Layer == 2)
            {
                WinterVisuals.Crystal(e.Graphics,flake.X,flake.Y,r*1.25f,(float)_clock.Elapsed.TotalSeconds*.2f+flake.Phase,Color.FromArgb((int)(alpha*.65f),255,255,255));
            }
        }
        var baseline = Ground;
        var moundPoints = new List<PointF>(_snowDepth.Length + 2) { new(0, baseline) };
        for (var i = 0; i < _snowDepth.Length; i++)
            moundPoints.Add(new PointF(i * _columnWidth + _columnWidth / 2f, Math.Max(0, baseline - _snowDepth[i])));
        moundPoints.Add(new PointF(ClientSize.Width, baseline));
        if (_snowDepth.Any(depth => depth > 0.05f))
        {
            using var mound = new GraphicsPath();
            mound.AddCurve(moundPoints.ToArray(), .35f);
            mound.CloseFigure();
            using var fill = new LinearGradientBrush(new Rectangle(0, Math.Max(0, baseline - 36), ClientSize.Width, 36),
                Color.White, Color.FromArgb(246, 246, 246), LinearGradientMode.Vertical);
            e.Graphics.FillPath(fill, mound);
            using var rim = new Pen(Color.FromArgb(220, 255, 255, 255), 1.2f);
            var top = new PointF[_snowDepth.Length];
            for (var i = 0; i < _snowDepth.Length; i++)
                top[i] = new PointF(i * _columnWidth + _columnWidth / 2f, Math.Max(0, baseline - _snowDepth[i]));
            if (top.Length > 1) e.Graphics.DrawCurve(rim, top, .35f);
        }
        foreach (var surface in _windowSurfaces.Values)
            DrawWindowSnow(e.Graphics, surface);
        DrawFallingSnow(e.Graphics);
        DrawProps(e.Graphics);
        DrawFestive(e.Graphics);
        if (_settings.GarlandsEnabled) DrawGarlands(e.Graphics);
        if (_settings.ChristmasTreesEnabled) DrawChristmasTrees(e.Graphics);
    }

    private void DrawGarlands(Graphics g)
    {
        var palette = Palettes[_settings.GarlandPalette];
        DrawGarlandSpan(g, 0, 22, ClientSize.Width, 18, 148, palette);
        foreach (var surface in _windowSurfaces.Values)
        {
            var r = surface.Bounds;
            if (r.Width < 110) continue;
            var y = r.Top - _screen.Bounds.Top;
            if (y < 0 || y > ClientSize.Height) continue;
            var state=g.Save();
            using var visible=new Region();visible.MakeEmpty();
            for(var i=0;i<surface.Visible.Length;i++)if(surface.Visible[i])visible.Union(new Rectangle(r.Left-_screen.Bounds.Left+i*_columnWidth,y-60,_columnWidth,70));
            g.SetClip(visible,CombineMode.Intersect);
            DrawGarlandSpan(g, r.Left - _screen.Bounds.Left, y, r.Width, 11, 112, palette, surface.Handle);
            g.Restore(state);
        }
    }

    private void DrawGarlandSpan(Graphics g, float left, float top, float width, float sag, float swagTarget, Color[] palette, nint surface = default)
    {
        if (width < 110) return;
        const float inset = 14;
        var span = Math.Max(40, width - inset * 2);
        var swags = Math.Max(2, (int)MathF.Round(span / swagTarget));
        var step = span / swags;
        var wirePath = new GraphicsPath();
        wirePath.StartFigure();
        wirePath.AddLine(left + inset, top - 1, left + inset, top - 1);
        for (var i = 0; i < swags; i++)
        {
            var x0 = left + inset + i * step;
            var x1 = x0 + step;
            wirePath.AddBezier(x0, top - 1, x0 + step / 3, top - 1 - sag * 2,
                x0 + step * 2 / 3, top - 1 - sag * 2, x1, top - 1);
        }
        using (wirePath)
        using (var wire = new Pen(Color.FromArgb(235, 23, 61, 36), 1.45f)) { wire.StartCap = LineCap.Round; wire.EndCap = LineCap.Round; g.DrawPath(wire, wirePath); }
        var bulbIndex = 0;
        for (var s = 0; s < swags; s++)
        for (var k = 0; k < 4; k++)
        {
            var u = (k + .5f) / 4f;
            var x = left + inset + s * step + u * step;
            var y = top - 1 - 4 * u * (1 - u) * sag;
            var color = palette[bulbIndex % palette.Length];
            DrawReactiveBulb(g,x,y,color,bulbIndex,surface);
            bulbIndex++;
        }
    }

    private void DrawChristmasTrees(Graphics g)
    {
        foreach(var tree in _trees)
        {
            var state=g.Save();g.TranslateTransform(tree.X,tree.Y);
            var elapsed=.34f-tree.Shake;var shake=tree.Shake>0?MathF.Sin(elapsed/.34f*MathF.PI*4)*.11f*(tree.Shake/.34f):0;
            g.RotateTransform(shake*180/MathF.PI);DrawChristmasTree(g,0,0,tree.Scale);
            PointF[] slots=[new(-14,20),new(13,23),new(0,28),new(-11,36),new(11,40),new(-6,48),new(7,52),new(-3,58),new(4,63)];
            for(var i=0;i<tree.Gifts;i++){var slot=slots[i%9];var giftState=g.Save();g.TranslateTransform(slot.X*tree.Scale,-slot.Y*tree.Scale);g.ScaleTransform(.54f*tree.Scale,.54f*tree.Scale);DrawGift(g,0,0,i%4);g.Restore(giftState);}
            g.Restore(state);
        }
    }

    private void DrawChristmasTree(Graphics g, float x, float baseY, float scale)
    {
        using var trunk = new SolidBrush(Color.FromArgb(255, 112, 64, 33));
        g.FillRectangle(trunk, x - 5.5f * scale, baseY - 14 * scale, 11 * scale, 14 * scale);
        var tiers = new (float bottom, float top, float halfWidth, Color color)[]
        {
            (11,38,28,Color.FromArgb(255,20,92,51)),(28,56,22,Color.FromArgb(255,26,112,64)),(46,72,15,Color.FromArgb(255,34,133,74))
        };
        foreach (var t in tiers)
        {
            using var path = new GraphicsPath();
            path.StartFigure();
            path.AddBezier(x, baseY - t.top * scale, x + t.halfWidth * .52f * scale, baseY - (t.bottom + t.top) * .5f * scale + 2 * scale,
                x + t.halfWidth * .52f * scale, baseY - t.bottom * scale, x + t.halfWidth * scale, baseY - t.bottom * scale);
            path.AddBezier(x + t.halfWidth * scale, baseY - t.bottom * scale, x + t.halfWidth * .45f * scale, baseY - (t.bottom - 2) * scale,
                x + t.halfWidth * .2f * scale, baseY - (t.bottom + 6) * scale, x, baseY - (t.bottom + 3.5f) * scale);
            path.AddBezier(x, baseY - (t.bottom + 3.5f) * scale, x - t.halfWidth * .2f * scale, baseY - (t.bottom + 6) * scale,
                x - t.halfWidth * .45f * scale, baseY - (t.bottom - 2) * scale, x - t.halfWidth * scale, baseY - t.bottom * scale);
            path.AddBezier(x - t.halfWidth * scale, baseY - t.bottom * scale, x - t.halfWidth * .52f * scale, baseY - t.bottom * scale,
                x - t.halfWidth * .52f * scale, baseY - (t.bottom + t.top) * .5f * scale + 2 * scale, x, baseY - t.top * scale);
            path.CloseFigure();
            using var fill = new SolidBrush(t.color);
            using var edge = new Pen(Color.FromArgb(180, 10, 53, 31), 1);
            g.FillPath(fill, path); g.DrawPath(edge, path);
            using var snow = new Pen(Color.FromArgb(245, 255, 255, 255), 2);
            snow.StartCap = LineCap.Round; snow.EndCap = LineCap.Round;
            g.DrawBezier(snow, x - t.halfWidth * .82f * scale, baseY - (t.bottom + 2.2f) * scale,
                x - t.halfWidth * .65f * scale, baseY - (t.bottom + 1.5f) * scale,
                x - t.halfWidth * .35f * scale, baseY - (t.bottom + 1.5f) * scale,
                x - t.halfWidth * .18f * scale, baseY - (t.bottom + 6) * scale);
            g.DrawBezier(snow, x + t.halfWidth * .2f * scale, baseY - (t.bottom + 5.8f) * scale,
                x + t.halfWidth * .42f * scale, baseY - (t.bottom + 1.2f) * scale,
                x + t.halfWidth * .65f * scale, baseY - (t.bottom + 1.2f) * scale,
                x + t.halfWidth * .8f * scale, baseY - (t.bottom + 2) * scale);
        }
        var bulbs = new (float x, float y, Color color)[]
        {
            (-12,20,Color.IndianRed),(6,23,Color.Gold),(16,17,Color.DarkOrange),(-8,37,Color.Gold),(9,41,Color.IndianRed),(0,56,Color.Wheat)
        };
        foreach (var b in bulbs)
        {
            var bx = x + b.x * scale; var by = baseY - b.y * scale;
            using var glow = new SolidBrush(Color.FromArgb(55, b.color)); g.FillEllipse(glow, bx - 6 * scale, by - 6 * scale, 12 * scale, 12 * scale);
            using var bulb = new SolidBrush(b.color); g.FillEllipse(bulb, bx - 2.3f * scale, by - 2.3f * scale, 4.6f * scale, 4.6f * scale);
        }
        var giftColors = new[] { Color.FromArgb(235, 220, 50, 56), Color.FromArgb(235, 37, 130, 72) };
        for (var i = 0; i < 2; i++)
        {
            var gx = x + (i == 0 ? -15 : 14) * scale; var gy = baseY - 5 * scale; var size = (i == 0 ? 11 : 10) * scale;
            using var box = new SolidBrush(giftColors[i]); g.FillRectangle(box, gx - size / 2, gy - size * .43f, size, size * .86f);
            using var ribbon = new SolidBrush(Color.FromArgb(255, 250, 206, 82)); g.FillRectangle(ribbon, gx - scale, gy - size * .43f, 2 * scale, size * .86f);
        }
        var star = new PointF[10];
        for (var i = 0; i < 10; i++)
        {
            var a = i * MathF.PI / 5 - MathF.PI / 2;
            var r = (i % 2 == 0 ? 7.2f : 3.2f) * scale * (1+.08f*MathF.Sin((float)_clock.Elapsed.TotalSeconds*2.6f));
            star[i] = new PointF(x + MathF.Cos(a) * r, baseY - 76 * scale + MathF.Sin(a) * r);
        }
        using var starBrush = new SolidBrush(Color.FromArgb(255, 255, 215, 55));
        using var starEdge = new Pen(Color.FromArgb(230, 255, 245, 180), .8f);
        g.FillPolygon(starBrush, star); g.DrawPolygon(starEdge, star);
    }

    private void UpdateProps(double now, float dt, int width, int height)
    {
        if (!_settings.SnowballsEnabled) return;
        foreach (var prop in _props.ToArray())
        {
            if (!_props.Contains(prop) || ReferenceEquals(prop, _dragProp)) continue;
            if(prop.Below is not null)
            {
                if(_props.Contains(prop.Below))continue;
                prop.Below=null;prop.Snowman=false;prop.Falling=true;prop.DropY=prop.Y;
            }
            if(!prop.Falling && prop.Support!=0 && (!_windowSurfaces.TryGetValue(prop.Support,out var resting) || prop.X+_screen.Bounds.Left<resting.Bounds.Left || prop.X+_screen.Bounds.Left>=resting.Bounds.Right))
            {prop.Falling=true;prop.DropY=prop.Y;prop.Support=0;}

            if(!prop.Falling && Math.Abs(prop.Velocity)<1)
            {
                float restingTop=Ground-GetSnowDepth(prop.X);
                if(prop.Support!=0 && _windowSurfaces.TryGetValue(prop.Support,out var supported))
                {
                    var c=Math.Clamp((int)(prop.X+_screen.Bounds.Left-supported.Bounds.Left)/_columnWidth,0,supported.Depth.Length-1);
                    restingTop=supported.Bounds.Top-_screen.Bounds.Top-supported.Depth[c];
                }
                prop.Y=restingTop-prop.Radius;
            }
            var previousPoint=new PointF(prop.X,prop.Y);
            var previousBottom = prop.Y + prop.Radius;
            prop.Velocity += 900 * dt;
            prop.X += prop.VX * dt;
            if(!prop.Snowman && !_props.Any(p=>p.Below==prop))prop.RollAngle+=prop.VX*dt/Math.Max(1,prop.Radius);
            prop.Y += prop.Velocity * dt;
            if(HitProjectile(prop,previousPoint,now))continue;
            var floor = FindFloor(prop.X, previousBottom, prop.Y + prop.Radius, out var support);
            if (prop.Y + prop.Radius >= floor && prop.Velocity >= 0)
            {
                var taskbar=_settings.SnowOnTaskbar && Ground<ClientSize.Height;
                var shouldShatter=prop.Shooter is not null || prop.BurstOnLand || prop.Falling && (support==0 && (!taskbar || floor-prop.DropY>95 || Math.Abs(prop.Velocity)>250));
                if (shouldShatter) { Shatter(prop,floor,support); continue; }
                if(prop.Falling && TryStack(prop))continue;
                prop.Y = floor - prop.Radius;
                prop.Velocity = 0;prop.Falling=false;
                prop.VX *= MathF.Pow(.12f, dt);
                prop.Support = support;
                if (_windowSurfaces.TryGetValue(support, out var surface)) prop.SupportX = prop.X - (surface.Bounds.Left - _screen.Bounds.Left);
            }
            if (prop.X < -60 || prop.X > width + 60 || prop.Y > height + 100) _props.Remove(prop);
        }
        SyncStacks();
    }

    private void DrawProps(Graphics g)
    {
        foreach(var prop in _props)DrawSnowball(g,prop.X,prop.Y,prop.Radius,prop.RollAngle);
        foreach(var root in _props.Where(p=>p.Below is null && p.Snowman))
        {
            var stack=StackFrom(root);if(stack.Count==3)DrawStackDecoration(g,stack[2],stack[1]);
        }
    }

    private static void DrawSnowball(Graphics g,float x,float y,float radius,float angle=0)
        =>SnowballArtwork.Draw(g,x,y,radius,angle);

    private float GetSnowDepth(float x)
    {
        var index = Math.Clamp((int)(x / _columnWidth), 0, _snowDepth.Length - 1);
        return _snowDepth[index];
    }

    private void AddSnow(float x, float radius)
    {
        if(_cleanupRunning||_cleanupGrace>0)return;
        SessionStats.Landed++;
        var index = Math.Clamp((int)(x / _columnWidth), 0, _snowDepth.Length - 1);
        var amount = Math.Clamp(radius * 0.16f, 0.12f, 1.15f);
        _snowDepth[index] = Math.Min(_settings.SnowDepth, _snowDepth[index] + amount);
        for (var offset = 1; offset <= 3; offset++)
        {
            var weight = offset switch { 1 => .75f, 2 => .45f, _ => .2f };
            if (index - offset >= 0) _snowDepth[index - offset] = Math.Min(_settings.SnowDepth, _snowDepth[index - offset] + amount * weight);
            if (index + offset < _snowDepth.Length) _snowDepth[index + offset] = Math.Min(_settings.SnowDepth, _snowDepth[index + offset] + amount * weight);
        }
    }

    private void RefreshWindows()
    {
        var pollNow=_clock.Elapsed.TotalSeconds;var elapsed=(float)Math.Clamp(pollNow-_lastWindowPoll,.016,1);_lastWindowPoll=pollNow;
        var seen = new HashSet<IntPtr>();
        var occluders = new List<Rectangle>();
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out var processId);
            if (!IsWindowVisible(hwnd) || IsIconic(hwnd) || processId == (uint)Environment.ProcessId) return true;
            if (DwmGetWindowAttribute(hwnd, 14, out var cloaked, sizeof(int)) == 0 && cloaked != 0) return true;
            if (DesktopNative.IsShell(hwnd)) return true;
            if (!GetWindowRect(hwnd, out var native)) return true;
            if (DesktopNative.VisibleFrame(hwnd, out var frame)) native = new NativeRect { Left = frame.Left, Top = frame.Top, Right = frame.Right, Bottom = frame.Bottom };
            var rect = Rectangle.FromLTRB(native.Left, native.Top, native.Right, native.Bottom);
            if (rect.Width < 100 || rect.Height < 80 || !rect.IntersectsWith(_screen.Bounds)) return true;
            if (!_settings.SnowOnWindows) return true;
            seen.Add(hwnd);
            if (_windowSurfaces.TryGetValue(hwnd, out var old))
            {
                UpdateSurface(old,rect,elapsed);
            }
            else
            {
                var cols = Math.Max(1, (rect.Width + _columnWidth - 1) / _columnWidth);
                _windowSurfaces[hwnd] = new WindowSurface(hwnd, rect, cols);
            }
            var current = _windowSurfaces[hwnd];
            current.Visible = Enumerable.Range(0, current.Depth.Length).Select(i => !occluders.Any(r => r.Contains(rect.Left + i * _columnWidth, rect.Top - 1))).ToArray();
            occluders.Add(rect);
            return true;
        }, IntPtr.Zero);
        foreach (var hwnd in _windowSurfaces.Keys.Where(hwnd => !seen.Contains(hwnd)).ToArray())
        {
            RemoveSurface(hwnd);
        }
    }

    private bool TryLandOnWindow(Flake flake, float previousY)
    {
        var globalX = flake.X + _screen.Bounds.Left;
        foreach (var surface in _windowSurfaces.Values)
        {
            var rect = surface.Bounds;
            if (globalX < rect.Left || globalX >= rect.Right) continue;
            var localX = (int)(globalX - rect.Left);
            var col = Math.Clamp(localX / _columnWidth, 0, surface.Depth.Length - 1);
            if (!surface.Visible[col]) continue;
            var topY = rect.Top - _screen.Bounds.Top - surface.Depth[col];
            if (previousY + flake.Radius > topY || flake.Y + flake.Radius < topY) continue;
            if(_cleanupRunning||_cleanupGrace>0){flake.Settled=true;return true;}
            var amount = Math.Clamp(flake.Radius * .16f, .12f, 1.15f);
            for (var offset = -3; offset <= 3; offset++)
            {
                var i = col + offset;
                if (i < 0 || i >= surface.Depth.Length) continue;
                var weight = Math.Abs(offset) switch { 0 => 1f, 1 => .75f, 2 => .45f, _ => .2f };
                surface.Depth[i] = Math.Min(_settings.SnowDepth, surface.Depth[i] + amount * weight);
            }
            SessionStats.Landed++;
            flake.Settled = true;
            flake.Surface = surface.Handle;
            flake.Y = topY - flake.Radius;
            return true;
        }
        return false;
    }

    private void DrawWindowSnow(Graphics graphics, WindowSurface surface)
    {
        var topY = surface.Bounds.Top - _screen.Bounds.Top;
        if (topY < 0 || topY >= ClientSize.Height || !surface.Depth.Any(d => d > .05f)) return;
        var left = surface.Bounds.Left - _screen.Bounds.Left;
        var state=graphics.Save();
        using var visible=new Region();visible.MakeEmpty();
        for(var i=0;i<surface.Visible.Length;i++)if(surface.Visible[i])visible.Union(new Rectangle(left+i*_columnWidth,topY-60,_columnWidth,65));
        graphics.SetClip(visible,CombineMode.Intersect);
        var points = new List<PointF>(surface.Depth.Length + 2) { new(left, topY) };
        for (var i = 0; i < surface.Depth.Length; i++)
            points.Add(new PointF(left + i * _columnWidth + _columnWidth / 2f, topY - surface.Depth[i]));
        points.Add(new PointF(left + surface.Bounds.Width, topY));
        using var path = new GraphicsPath();
        path.AddCurve(points.ToArray(), .35f);
        path.CloseFigure();
        using var brush = new LinearGradientBrush(new Rectangle(left, Math.Max(0, topY - 34), surface.Bounds.Width, 34),
            Color.White, Color.FromArgb(246, 246, 246), LinearGradientMode.Vertical);
        graphics.FillPath(brush, path);
        using var rim = new Pen(Color.FromArgb(220, 255, 255, 255), 1.15f);
        graphics.DrawCurve(rim, points.Skip(1).Take(surface.Depth.Length).ToArray(), .35f);
        graphics.Restore(state);
    }

    private int FindTaskbarTop()
    {
        var data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        var state = SHAppBarMessage(AbmGetState, ref data).ToUInt64();
        if ((state & AbsAutoHide) != 0) return ClientSize.Height;
        data = new AppBarData { Size = Marshal.SizeOf<AppBarData>() };
        if (SHAppBarMessage(AbmGetTaskbarPos, ref data) == UIntPtr.Zero) return ClientSize.Height;
        var taskbar = new Rectangle(data.Rect.Left, data.Rect.Top,
            data.Rect.Right - data.Rect.Left, data.Rect.Bottom - data.Rect.Top);
        if (!taskbar.IntersectsWith(_screen.Bounds)) return ClientSize.Height;
        if (taskbar.Width >= taskbar.Height && taskbar.Bottom >= _screen.Bounds.Bottom - 2)
            return Math.Clamp(taskbar.Top - _screen.Bounds.Top, 0, ClientSize.Height);
        if (taskbar.Left <= _screen.Bounds.Left && taskbar.Right < _screen.Bounds.Right)
            return ClientSize.Height;
        if (taskbar.Top > _screen.Bounds.Top)
            return Math.Clamp(taskbar.Top - _screen.Bounds.Top, 0, ClientSize.Height);
        return ClientSize.Height;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _timer.Stop();
        _timer.Dispose();
        _frame?.Dispose();
        base.OnFormClosed(e);
    }
}
