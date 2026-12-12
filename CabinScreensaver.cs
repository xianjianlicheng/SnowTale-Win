using System.Drawing.Drawing2D;

namespace SnowTale.Windows;

internal sealed partial class CabinScreensaver : Form
{
    private readonly System.Windows.Forms.Timer _timer=new(){Interval=33};
    private readonly Image? _background;
    private readonly Point _initialMouse=Cursor.Position;
    private readonly DateTime _started=DateTime.Now;
    private readonly Random _random=new();
    private readonly System.Diagnostics.Stopwatch _clock=System.Diagnostics.Stopwatch.StartNew();
    private double _previousTime, _nextFlight=8, _flightStart=-1;
    private float _flightDirection=-1, _flightY;
    private readonly List<(float x,float y,double born)> _trail=[];
    private double _lastTrail;
    private Bitmap? _scaledBackground;
    private bool _previewFlight;
    internal event Action? ExitRequested;
    internal CabinScreensaver(Screen screen, bool lowPower=false, Func<string>? musicTitle=null)
    {
        _lowPower=lowPower;_musicTitle=musicTitle;_timer.Interval=lowPower?50:33;
        FormBorderStyle=FormBorderStyle.None;StartPosition=FormStartPosition.Manual;Bounds=screen.Bounds;
        ShowInTaskbar=false;TopMost=true;DoubleBuffered=true;BackColor=Color.FromArgb(16,24,34);KeyPreview=true;
        var path=Path.Combine(AppContext.BaseDirectory,"assets","screensaver_bg.jpg");
        if(File.Exists(path)) _background=Image.FromFile(path);
        CreateAtmosphere();
        _timer.Tick+=(_,_)=>
        {
            var now=_clock.Elapsed.TotalSeconds;var dt=(float)Math.Clamp(now-_previousTime,0,.05);_previousTime=now;
            if(_flightStart<0 && now>=_nextFlight){_flightStart=now;_flightDirection*=-1;_flightY=Height*(.32f+(float)_random.NextDouble()*.10f);}
            if(_flightStart>=0)
            {
                var progress=(float)((now-_flightStart)/11);
                if(progress>1){_flightStart=-1;_nextFlight=now+15+_random.NextDouble()*7;}
                else if(now-_lastTrail>=.06){var point=FlightPoint(progress);_trail.Add((point.X-_flightDirection*32,point.Y,now));_lastTrail=now;}
            }
            _trail.RemoveAll(p=>now-p.born>1.1);
            StepAtmosphere(dt,now);
            if((DateTime.Now-_started).TotalSeconds>1 && (Math.Abs(Cursor.Position.X-_initialMouse.X)>5||Math.Abs(Cursor.Position.Y-_initialMouse.Y)>5)) ExitRequested?.Invoke();
            Invalidate();
        };
        KeyDown+=(_,_)=>ExitRequested?.Invoke();MouseDown+=(_,_)=>ExitRequested?.Invoke();_timer.Start();
    }
    private PointF FlightPoint(float p)
    {
        var start=_flightDirection>0?-150:Width+150;var end=_flightDirection>0?Width+150:-150;
        return new(start+(end-start)*p,_flightY-MathF.Sin(p*MathF.PI)*44-MathF.Sin(p*MathF.PI*4)*5);
    }
    internal void PreviewFlight(){_previewFlight=true;_flightY=Height*.38f;}
    internal void StopAnimationForTest()=>_timer.Stop();
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        if(_background is not null)
        {
            if(_scaledBackground is null || _scaledBackground.Size!=ClientSize)
            {
                _scaledBackground?.Dispose();_scaledBackground=new Bitmap(Math.Max(1,Width),Math.Max(1,Height));
                using var backdrop=Graphics.FromImage(_scaledBackground);backdrop.InterpolationMode=InterpolationMode.HighQualityBicubic;
                var scale=Math.Max(Width/(float)_background.Width,Height/(float)_background.Height);
                var w=_background.Width*scale;var h=_background.Height*scale;backdrop.DrawImage(_background,(Width-w)/2,(Height-h)/2,w,h);
            }
            var zoom=_lowPower?1:WinterVisuals.ZoomAt(_clock.Elapsed.TotalSeconds);
            var scaledW=Width*zoom;var scaledH=Height*zoom;
            g.DrawImage(_scaledBackground,(Width-scaledW)/2,(Height-scaledH)/2,scaledW,scaledH);
        }
        using var tint=new SolidBrush(Color.FromArgb(65,10,17,30));g.FillRectangle(tint,ClientRectangle);
        var nowSeconds=_clock.Elapsed.TotalSeconds;
        DrawAtmosphere(g,nowSeconds);
        foreach(var spark in _trail){var alpha=Math.Clamp(1-(nowSeconds-spark.born)/1.1,0,1);using var b=new SolidBrush(Color.FromArgb((int)(alpha*204),255,224,122));g.FillEllipse(b,spark.x-3,spark.y-3,6,6);}
        if(_previewFlight || _flightStart>=0){var p=_previewFlight?.5f:(float)((nowSeconds-_flightStart)/11);if(p<=1){var point=FlightPoint(p);GoldenSleigh.Draw(g,point.X,point.Y,_flightDirection,(float)nowSeconds);}}
        DrawClock(g);
    }
    protected override void Dispose(bool disposing){if(disposing){_timer.Dispose();_background?.Dispose();_scaledBackground?.Dispose();}base.Dispose(disposing);}
}
