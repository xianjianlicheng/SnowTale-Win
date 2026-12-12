using System.Drawing.Drawing2D;
namespace SnowTale.Windows;
internal sealed partial class SnowOverlayForm
{
    private float _cleanupGrace;
    private bool _cleanupRunning;
    private void AddPlow(nint surface,float left,float right,float y,float scale)
    {
        var start=surface==0?right+78*scale:right-18*scale;
        var end=surface==0?left-78*scale:left+4*scale;
        var duration=Math.Min(7,Math.Max(1.8f,7*(right-left)/ClientSize.Width));
        _plows.Add(new Plow{X=start,Y=y,Surface=surface,Scale=scale,PreviousFront=start-42*scale,EndX=end,BaseSpeed=(end-start)/duration});
    }
    private void SpraySnow(float x,float y,float vx,float vy,nint source,bool discard,float area=16)
    {
        if(_fallingSnow.Count>=900)return;
        _fallingSnow.Add(new FallingSnow{X=x,Y=y,VX=vx,VY=discard&&vy<0?vy*1.15f:vy,Source=source,SourceY=y,Area=area,Discard=discard,VisualScale=discard?1.25f:1});
    }
    private bool DodgePlow(Pet pet)
    {
        if(pet==_dragPet||pet.WallSide!=0||pet.LadderTime>=0||Math.Abs(pet.VY)>.01f)return false;
        foreach(var plow in _plows)
        {
            if(plow.Falling||plow.Surface!=pet.Support)continue;
            if(Math.Abs(plow.Y-(pet.Y+20))<24&&Math.Abs(plow.X-pet.X)<62)
            {pet.VY=-280;pet.AirTime=0;pet.Parachute=false;Burst(pet.X,pet.Y-2,8,Color.Gold);return true;}
        }
        return false;
    }
    private void UpdatePlows(float dt)
    {
        _cleanupGrace=Math.Max(0,_cleanupGrace-dt);
        foreach(var p in _plows.ToArray())
        {
            if(p.Falling)
            {
                p.FallAge+=dt;p.X-=75*p.Scale*dt;p.VY+=810*dt;p.Y+=p.VY*dt;
                if(p.FallAge>=.72f)_plows.Remove(p);continue;
            }
            float[] depth=_snowDepth;bool[]? visible=null;float left=0;
            if(p.Surface!=0)
            {
                if(!_windowSurfaces.TryGetValue(p.Surface,out var surface)){_plows.Remove(p);continue;}
                depth=surface.Depth;visible=surface.Visible;left=surface.Bounds.Left-_screen.Bounds.Left;p.Y=surface.Bounds.Top-_screen.Bounds.Top;p.EndX=left+4*p.Scale;
            }
            p.X+=p.BaseSpeed*(float)_settings.PlowSpeed*dt;
            var front=p.X-42*p.Scale;var low=Math.Min(p.PreviousFront,front);var high=Math.Max(p.PreviousFront,front);float gathered=0;
            for(var c=0;c<depth.Length;c++)
            {
                var x=left+(c+.5f)*_columnWidth;if(x<low||x>=high||depth[c]<=.4f||visible is not null&&!visible[c])continue;
                var h=depth[c];gathered+=h;depth[c]=0;
                var count=(int)(h/4.5f);if(_random.NextDouble()<h/4.5f-count)count++;
                for(var k=0;k<count;k++)SpraySnow(x,p.Y-(float)_random.NextDouble()*Math.Min(14,h),_random.Next(-320,-139),-_random.Next(90,221),p.Surface,true);
            }
            foreach(var root in _props.Where(b=>b.Below is null&&b!=_dragProp&&!b.Falling&&b.Support==p.Surface&&b.X>=low&&b.X<=high).ToArray())
                foreach(var part in StackFrom(root)){Burst(part.X,part.Y,12);_props.Remove(part);}
            p.PreviousFront=front;p.WaveMass=Math.Clamp(p.WaveMass*(1-dt*1.4f)+gathered*.28f,0,32);
            p.WaveWidth=18+p.WaveMass*1.5f;
            if(p.Surface!=0)
            {
                var available=(p.X-left)/p.Scale-37;
                if(available<p.WaveWidth&&p.WaveMass>0)
                {
                    var shed=Math.Min(p.WaveMass,Math.Max(4,p.WaveMass*9)*dt);p.WaveMass-=shed;
                    var count=Math.Clamp((int)Math.Ceiling(shed*.9f),1,6);
                    for(var i=0;i<count;i++)SpraySnow(left-_random.Next(0,7),p.Y-_random.Next(0,9),_random.Next(-95,-21),_random.Next(-35,36),p.Surface,false);
                    p.WaveWidth=Math.Max(0,Math.Min(p.WaveWidth,available));
                }
            }
            if(p.X<=p.EndX)
            {
                if(p.Surface!=0)
                {
                    for(var i=0;i<12;i++)SpraySnow(left+_random.Next(-5,5),p.Y-_random.Next(2,13),_random.Next(-110,-24),_random.Next(-65,21),p.Surface,false);
                    p.Falling=true;p.WaveMass=0;p.VY=0;
                }
                else _plows.Remove(p);
            }
        }
        if(_cleanupRunning&&!_plows.Any(p=>!p.Falling))
        {
            _cleanupRunning=false;_cleanupGrace=1.2f;Array.Clear(_snowDepth);foreach(var s in _windowSurfaces.Values)Array.Clear(s.Depth);
        }
    }
    private void DrawSnowWave(Graphics g,Plow p)
    {
        if(p.WaveMass<=.6f||p.WaveWidth<3||p.Falling)return;
        var w=p.WaveWidth;var h=5+p.WaveMass*.72f;using var path=new GraphicsPath();
        // The drawing matrix mirrors local +x into the direction of travel (left).
        path.AddBezier(37,0,37+w*.10f,h*.6f,37+w*.25f,h,37+w*.45f,h);
        path.AddBezier(37+w*.45f,h,37+w*.67f,h*.77f,37+w*.85f,h*.43f,37+w,0);path.CloseFigure();
        using var fill=new SolidBrush(Color.White);using var edge=new Pen(Color.FromArgb(220,240,240,240),.6f);g.FillPath(fill,path);g.DrawPath(edge,path);
    }
}
