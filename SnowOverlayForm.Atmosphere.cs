using System.Drawing.Drawing2D;

namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm
{
    private sealed class BulbMotion { public double Touched=-100;public float Direction=1; }
    private readonly Dictionary<(nint surface,int index),BulbMotion> _bulbMotion=[];
    private readonly List<Meteor> _meteors=[];
    private double _nextMeteor=18;
    private Point _garlandMouse;
    private bool _garlandMouseMoved;
    private float _garlandMouseDirection;
    private sealed class Meteor { public float X,Y,DX,DY,Age; }
    internal bool MusicPlaying {get;set;}
    private static float SwingAt(float elapsed)
    {
        float[] times=[0,.08f,.20f,.31f,.41f,.50f];float[] angles=[0,.44f,-.28f,.14f,-.05f,0];
        for(var i=1;i<times.Length;i++)if(elapsed<=times[i])return angles[i-1]+(angles[i]-angles[i-1])*(elapsed-times[i-1])/(times[i]-times[i-1]);
        return 0;
    }
    private void UpdateAtmosphere(double now,float dt)
    {
        var mouse=PointToClient(Cursor.Position);var dx=mouse.X-_garlandMouse.X;var dy=mouse.Y-_garlandMouse.Y;
        _garlandMouseMoved=dx*dx+dy*dy>2.25f;_garlandMouseDirection=dx>=0?1:-1;_garlandMouse=mouse;
        foreach(var key in _bulbMotion.Keys.Where(k=>k.surface!=0&&!_windowSurfaces.ContainsKey(k.surface)).ToArray())_bulbMotion.Remove(key);
        if(!_settings.LowPower && now>=_nextMeteor)
        {
            _nextMeteor=now+20+_random.NextDouble()*16;
            var dir=_random.Next(2)==0?1:-1;
            _meteors.Add(new Meteor {X=ClientSize.Width*(dir>0?.06f:.52f)+(float)_random.NextDouble()*ClientSize.Width*.42f,Y=ClientSize.Height*(.05f+(float)_random.NextDouble()*.25f),DX=dir*(320+(float)_random.NextDouble()*180),DY=115+(float)_random.NextDouble()*80});
        }
        foreach(var m in _meteors.ToArray()){m.Age+=dt;if(m.Age>=1.05f)_meteors.Remove(m);}
    }
    private void DrawMeteors(Graphics g)
    {
        foreach(var m in _meteors)
        {
            var p=Math.Min(1,m.Age/1.05f);var eased=1-(1-p)*(1-p);var x=m.X+m.DX*eased;var y=m.Y+m.DY*eased;
            var alpha=Math.Clamp(1-(m.Age-.45f)/.6f,0,1);
            using var glow=new Pen(Color.FromArgb((int)(alpha*130),148,224,255),9){StartCap=LineCap.Round,EndCap=LineCap.Round};
            using var core=new Pen(Color.FromArgb((int)(alpha*235),255,250,219),2){StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawLine(glow,x,y,x-m.DX*.36f,y-m.DY*.36f);g.DrawLine(core,x,y,x-m.DX*.36f,y-m.DY*.36f);
            using var head=new SolidBrush(Color.FromArgb((int)(alpha*255),255,245,184));g.FillEllipse(head,x-4.2f,y-4.2f,8.4f,8.4f);
        }
    }
    private void DrawReactiveBulb(Graphics g,float x,float y,Color color,int index,nint surface)
    {
        var key=(surface,index);if(!_bulbMotion.TryGetValue(key,out var motion))_bulbMotion[key]=motion=new BulbMotion();
        var now=_clock.Elapsed.TotalSeconds;
        if(_garlandMouseMoved && now-motion.Touched>.35 && Math.Pow(_garlandMouse.X-x,2)+Math.Pow(_garlandMouse.Y-(y-4.5f),2)<400)
        {motion.Touched=now;motion.Direction=_garlandMouseDirection;Burst(x,y-5,2,color);}
        var elapsed=(float)(now-motion.Touched);var boost=Math.Max(0,1-elapsed*1.65f);
        var frequency=1.2+_settings.TwinkleSpeed*7.8;var amplitude=.22+_settings.TwinkleSpeed*.65;
        var phase=.5+.5*Math.Sin(now*frequency*(MusicPlaying?1.45:1)+index*1.7);
        var alpha=Math.Clamp(1-amplitude+amplitude*phase+boost*.65,.18,1);var scale=(float)(.85+.28*phase+boost*.55);
        var state=g.Save();g.TranslateTransform(x,y);g.RotateTransform(SwingAt(elapsed)*motion.Direction*180/MathF.PI);g.ScaleTransform(scale,scale);
        using(var cap=new SolidBrush(Color.FromArgb(204,169,81)))g.FillRectangle(cap,-1.4f,-2.5f,2.8f,2.4f);
        using(var glow=new SolidBrush(Color.FromArgb((int)(alpha*60),color)))g.FillEllipse(glow,-11,-16,22,22);
        using(var bulb=new SolidBrush(Color.FromArgb((int)(alpha*255),(color.R+255)/2,(color.G+255)/2,(color.B+255)/2)))g.FillEllipse(bulb,-2.4f,-9,4.8f,6.8f);
        using(var glint=new SolidBrush(Color.FromArgb((int)(alpha*225),Color.White)))g.FillEllipse(glint,-1.5f,-7.3f,1.4f,1.4f);
        g.Restore(state);
    }
}
