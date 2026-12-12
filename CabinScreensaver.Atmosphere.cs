using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

internal sealed partial class CabinScreensaver
{
    private sealed class AmbientParticle {public float X,Y,BaseX,Size,Speed,Drift,Phase,Alpha,Rotation,RotationSpeed;public bool Crystal;}
    private readonly List<AmbientParticle> _ambientSnow=[];
    private readonly List<AmbientParticle> _motes=[];
    private readonly Func<string>? _musicTitle;
    private readonly bool _lowPower;
    private void CreateAtmosphere()
    {
        float R(float min,float max)=>min+(float)_random.NextDouble()*(max-min);
        for(var i=0;i<24;i++)_motes.Add(new AmbientParticle {X=R(Width*.05f,Width*.95f),Y=R(Height*.12f,Height*.92f),Size=R(4.5f,11),Speed=R(6,15),Phase=R(0,6.28f),Alpha=R(.16f,.4f)});
        foreach(var m in _motes)m.BaseX=m.X;
        for(var i=0;i<78;i++)
        {
            var layer=i%3;var crystal=i>=64;
            _ambientSnow.Add(new AmbientParticle {X=R(0,Width),Y=R(0,Height),Size=crystal?R(11,18):layer==0?R(2.5f,4.5f):layer==1?R(5,8):R(10,16),Speed=crystal?R(20,34):R(16,44),Drift=crystal?R(10,22):R(8,20),Phase=R(0,6.28f),Alpha=crystal?R(.24f,.46f):layer==0?R(.18f,.36f):layer==1?R(.28f,.52f):R(.10f,.20f),Crystal=crystal,RotationSpeed=crystal?R(-.8f,.8f):0});
        }
    }
    private void StepAtmosphere(float dt,double now)
    {
        foreach(var m in _motes){m.Y-=m.Speed*dt;m.X=m.BaseX+(float)Math.Sin(now*.75+m.Phase)*18;if(m.Y<Height*.08f)m.Y=Height*.92f;}
        foreach(var p in _ambientSnow)
        {
            p.Y+=p.Speed*dt;p.X+=(float)(Math.Sin(now*.75+p.Phase)*p.Drift+6)*dt;p.Rotation+=p.RotationSpeed*dt;
            if(p.Y>Height+22){p.Y=-22;p.X=_random.Next(Math.Max(1,Width));}
            if(p.X>Width+22)p.X=-22;else if(p.X< -22)p.X=Width+22;
        }
    }
    private void DrawAtmosphere(Graphics g,double now)
    {
        var fire=(float)(.20+.10*Math.Sin(now*6.2)+.05*Math.Cos(now*10.4));
        WinterVisuals.Glow(g,Width*.44f,Height*.58f,Width*.16f,Height*.18f,Color.FromArgb(255,122,36),fire);
        (float x,float y,float size,float alpha)[] spots=[(.64f,.82f,46,.26f),(.68f,.72f,62,.28f),(.61f,.66f,54,.24f),(.73f,.62f,66,.28f),(.66f,.54f,58,.26f),(.76f,.50f,72,.24f),(.58f,.52f,52,.22f),(.93f,.42f,68,.24f),(.96f,.34f,54,.22f)];
        for(var i=0;i<spots.Length;i++){var s=spots[i];WinterVisuals.Glow(g,Width*s.x,Height*(1-s.y),s.size,s.size,i%3==0?Color.FromArgb(255,230,143):Color.FromArgb(255,199,92),(float)(s.alpha*(.55+.52*Math.Sin(now*(1.3+i%4*.4)+i*1.1))));}
        foreach(var m in _motes)WinterVisuals.Glow(g,m.X,m.Y,m.Size,m.Size,Color.FromArgb(255,224,128),m.Alpha);
        foreach(var p in _ambientSnow)
            if(p.Crystal)WinterVisuals.Crystal(g,p.X,p.Y,p.Size/2,p.Rotation,Color.FromArgb((int)(p.Alpha*255),255,255,255));
            else WinterVisuals.Glow(g,p.X,p.Y,p.Size,p.Size,Color.White,p.Alpha);
    }
    private void DrawClock(Graphics g)
    {
        var scale=Math.Min(1,Math.Min(Width/900f,Height/760f));var top=72*scale;
        using var vignette=new LinearGradientBrush(new Rectangle(0,0,Width,Math.Max(1,(int)(Height*.42))),Color.FromArgb(117,5,5,8),Color.Transparent,LinearGradientMode.Vertical);
        g.FillRectangle(vignette,0,0,Width,Height*.42f);
        using var center=new StringFormat {Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
        using var dateFont=new Font("Microsoft YaHei UI",25*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        using var timeFont=new Font("Segoe UI",138*scale,FontStyle.Bold,GraphicsUnit.Pixel);
        using var small=new Font("Microsoft YaHei UI",13.5f*scale,FontStyle.Regular,GraphicsUnit.Pixel);
        using var hint=new Font("Microsoft YaHei UI",12*scale,FontStyle.Regular,GraphicsUnit.Pixel);
        var now=DateTime.Now;
        g.DrawString(now.ToString("M月d日 dddd",System.Globalization.CultureInfo.GetCultureInfo("zh-CN")),dateFont,Brushes.WhiteSmoke,new RectangleF(0,top,Width,34*scale),center);
        using(var shadow=new SolidBrush(Color.FromArgb(110,0,0,0)))g.DrawString(now.ToString("HH:mm"),timeFont,shadow,new RectangleF(0,top+29*scale,Width,165*scale),center);
        g.DrawString(now.ToString("HH:mm"),timeFont,Brushes.WhiteSmoke,new RectangleF(0,top+25*scale,Width,165*scale),center);
        var text=WinterVisuals.Countdown(now);var measured=g.MeasureString(text,small);var box=new RectangleF((Width-measured.Width-32*scale)/2,top+200*scale,measured.Width+32*scale,30*scale);
        using(var path=WinterVisuals.Capsule(box))using(var fill=new SolidBrush(Color.FromArgb(122,20,15,13)))using(var border=new Pen(Color.FromArgb(97,255,219,138),1)){g.FillPath(fill,path);g.DrawPath(border,path);}
        using(var warm=new SolidBrush(Color.FromArgb(245,255,237,189)))g.DrawString(text,small,warm,box,center);
        var title=_musicTitle?.Invoke()??"";if(title.Length>0)g.DrawString("♫  "+title,small,Brushes.LightCyan,new RectangleF(20,box.Bottom+8*scale,Width-40,24*scale),center);
        using var muted=new SolidBrush(Color.FromArgb(117,255,255,255));g.DrawString("移动鼠标或按任意键返回桌面 · SnowTale",hint,muted,new RectangleF(0,Height-45*scale,Width,24*scale),center);
    }
    internal void RunMessageLoopTest(List<string> log)
    {
        _previewFlight=false;var ticks=0;EventHandler count=(_,_)=>ticks++;
        using var context=new ApplicationContext();using var finish=new System.Windows.Forms.Timer {Interval=2000};
        finish.Tick+=(_,_)=>context.ExitThread();_timer.Tick+=count;_timer.Start();finish.Start();Application.Run(context);
        _timer.Stop();_timer.Tick-=count;SelfTest.Check(ticks>=5,$"Cabin real animation message loop ({ticks} ticks)",log);
    }
    internal void TestAtmosphere(List<string> log)
    {
        SelfTest.Check(_ambientSnow.Count==78&&_ambientSnow.Count(p=>p.Crystal)==14&&_motes.Count==24,"Cabin matches source particle counts: 64 soft, 14 crystal, 24 motes",log);
        var p=_ambientSnow[0];p.X=Width+30;p.Y=Height+30;StepAtmosphere(.016f,1);
        SelfTest.Check(p.Y== -22&&p.X>=0&&p.X<Width,"Cabin snow wraps without escaping screen",log);
        SelfTest.Check(WinterVisuals.ZoomAt(0)==1&&Math.Abs(WinterVisuals.ZoomAt(28)-1.045f)<.0001f&&WinterVisuals.ZoomAt(56)==1,"Cabin zoom follows original 56-second cycle",log);
        SelfTest.Check(WinterVisuals.Countdown(new(2026,12,24)).Contains("平安夜")&&WinterVisuals.Countdown(new(2026,12,25)).Contains("圣诞快乐"),"Christmas Eve and Christmas messages",log);
        SelfTest.Check(WinterVisuals.Countdown(new(2026,12,26)).Contains("364")&&WinterVisuals.Countdown(new(2028,1,1)).Contains("359"),"Countdown handles next year and leap year",log);
    }
}
