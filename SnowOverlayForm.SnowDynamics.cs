namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm
{
    // SnowScene.release / WINTER_IS_COMING.release: detached snow has gravity and lands below its source.
    private sealed class FallingSnow
    {
        public float X,Y,VX,VY,Area,SourceY,Age;
        public nint Source;
        public bool Discard;
        public float VisualScale=1;
    }
    private readonly List<FallingSnow> _fallingSnow=[];
    private double _lastWindowPoll;
    private readonly List<WindowSurface> _pendingSnow=[];
    private void ReleaseWindowSnow(WindowSurface surface,float vx,float vy)
    {
        var flingX=Math.Clamp(vx*.5f,-900,900);var flingY=Math.Clamp(vy*.4f,-500,300);
        var top=surface.Bounds.Top-_screen.Bounds.Top;
        foreach(var ball in _props.Where(p=>p.Support==surface.Handle && p.Below is null && p!=_dragProp))
        {
            ball.Falling=true;ball.DropY=ball.Y;ball.Support=0;
            ball.VX=flingX*.35f+_random.Next(-20,21);ball.Velocity=Math.Clamp(flingY*.25f,-140,60)-_random.Next(10,46);
        }
        if(_rollingBall?.Support==surface.Handle || _rollingBall?.Falling==true)_rollingBall=null;
        var slots=Math.Max(0,900-_fallingSnow.Count);
        var columns=Enumerable.Range(0,surface.Depth.Length).Where(c=>surface.Depth[c]>.05f).ToArray();
        if(slots==0)return; // Keep remaining snow in the pile until capacity is available.
        var total=columns.Sum(c=>surface.Depth[c]);var desired=Math.Max(1,(int)Math.Ceiling(total/3.5f));
        var budget=Math.Min(slots,desired);var areaPer=total*_columnWidth/budget;
        // Stratified sampling distributes a bounded number of clumps across the entire snow profile.
        float cumulative=0;var cursor=0;
        for(var i=0;i<budget&&columns.Length>0;i++)
        {
            var sample=(i+.5f)*total/budget;
            while(cursor<columns.Length-1 && cumulative+surface.Depth[columns[cursor]]<sample){cumulative+=surface.Depth[columns[cursor]];cursor++;}
            var c=columns[cursor];
            _fallingSnow.Add(new FallingSnow {X=surface.Bounds.Left-_screen.Bounds.Left+(c+.5f)*_columnWidth,Y=top-(float)_random.NextDouble()*surface.Depth[c],VX=flingX+_random.Next(-40,41),VY=flingY-_random.Next(10,81),Area=areaPer,Source=surface.Handle,SourceY=top});
        }
        Array.Clear(surface.Depth);
    }
    private void UpdateSurface(WindowSurface surface,Rectangle rect,float elapsed)
    {
        var dx=rect.Left-surface.Bounds.Left;var dy=rect.Top-surface.Bounds.Top;
        var resized=rect.Width!=surface.Bounds.Width;
        if(resized)
        {
            ReleaseWindowSnow(surface,0,0);
            if(surface.Depth.Any(d=>d>.05f))
            {
                var pending=new WindowSurface(surface.Handle,surface.Bounds,surface.Depth.Length){Depth=(float[])surface.Depth.Clone(),Visible=(bool[])surface.Visible.Clone()};
                _pendingSnow.Add(pending);Array.Clear(surface.Depth);
            }
        }
        else if(dx!=0 || dy!=0)
        {
            // As in the Swift source, snow is released at the window's newly observed top edge.
            surface.Bounds=rect;ReleaseWindowSnow(surface,dx/Math.Max(.016f,elapsed),dy/Math.Max(.016f,elapsed));
        }
        foreach(var pet in _pets.Where(p=>p.Support==surface.Handle && p!=_dragPet))
        {
            var speed=MathF.Sqrt(dx*dx+dy*dy)/Math.Max(.016f,elapsed);
            if(resized || speed>260 || pet.X+_screen.Bounds.Left<rect.Left+12 || pet.X+_screen.Bounds.Left>rect.Right-12){pet.Support=0;pet.VX=Math.Clamp(dx/Math.Max(.016f,elapsed)*.25f,-220,220);pet.VY=-100;}
            else {pet.X+=dx;pet.Y+=dy;}
        }
        surface.Bounds=rect;
        Array.Resize(ref surface.Depth,Math.Max(1,(rect.Width+_columnWidth-1)/_columnWidth));
        surface.Visible=Enumerable.Repeat(true,surface.Depth.Length).ToArray();
        SyncStacks();
    }
    private void RemoveSurface(nint id)
    {
        if(!_windowSurfaces.TryGetValue(id,out var surface))return;
        ReleaseWindowSnow(surface,0,0);
        // Keep the original position and source identity when the live clump budget is full.
        if(surface.Depth.Any(d=>d>.05f))_pendingSnow.Add(surface);
        _windowSurfaces.Remove(id);
        foreach(var pet in _pets.Where(p=>p.Support==id)){pet.Support=0;pet.VY=0;pet.AirTime=0;}
        foreach(var f in _flakes.Where(f=>f.Surface==id)){f.Surface=0;f.Settled=false;}
    }
    private void StepFallingSnow(float dt)
    {
        foreach(var pending in _pendingSnow.ToArray())
        {
            if(_fallingSnow.Count>=900)break;
            ReleaseWindowSnow(pending,0,0);
            if(!pending.Depth.Any(d=>d>.05f))_pendingSnow.Remove(pending);
        }
        foreach(var snow in _fallingSnow.ToArray())
        {
            var oldY=snow.Y;snow.Age+=dt;snow.VY+=900*dt;
            // SnowScene.stepFlakes: clumps lose horizontal momentum while the plow keeps moving.
            snow.VX*=Math.Max(0,1-1.2f*dt);
            snow.X+=(snow.VX+(float)(_settings.Wind/120.0*55))*dt;snow.Y+=snow.VY*dt;
            var floor=(float)Ground-GetSnowDepth(snow.X);WindowSurface? landing=null;
            foreach(var surface in _windowSurfaces.Values)
            {
                var top=surface.Bounds.Top-_screen.Bounds.Top;
                if(surface.Handle==snow.Source || top<=snow.SourceY+.5f)continue;
                var local=snow.X+_screen.Bounds.Left-surface.Bounds.Left;
                if(local<0 || local>=surface.Bounds.Width)continue;
                var col=Math.Clamp((int)local/_columnWidth,0,surface.Depth.Length-1);if(!surface.Visible[col])continue;
                var height=top-surface.Depth[col];
                if(oldY<=height+1 && snow.Y>=height && height<floor){floor=height;landing=surface;}
            }
            if(snow.VY>=0 && snow.Y>=floor && snow.X>=0 && snow.X<ClientSize.Width)
            {
                if(snow.Discard){_fallingSnow.Remove(snow);continue;}
                var depth=landing?.Depth??_snowDepth;var left=landing is null?0:landing.Bounds.Left-_screen.Bounds.Left;
                var col=Math.Clamp((int)((snow.X-left)/_columnWidth),0,depth.Length-1);
                var half=Math.Clamp((int)MathF.Sqrt(snow.Area)/_columnWidth,1,5);
                float weight=0;
                for(var k=-half;k<=half;k++){var c=col+k;if(c>=0&&c<depth.Length&&(landing is null||landing.Visible[c]))weight+=half+1-Math.Abs(k);}
                if(weight>0)for(var k=-half;k<=half;k++){var c=col+k;if(c>=0&&c<depth.Length&&(landing is null||landing.Visible[c]))depth[c]=Math.Min(_settings.SnowDepth,depth[c]+snow.Area/_columnWidth*(half+1-Math.Abs(k))/weight);}
                _fallingSnow.Remove(snow);
            }
            else if(snow.Y>ClientSize.Height+80 || snow.X< -120 || snow.X>ClientSize.Width+120 || snow.Age>12)_fallingSnow.Remove(snow);
        }
    }
    private void DrawFallingSnow(Graphics g)
    {
        using var snowBrush=new SolidBrush(Color.FromArgb(250,255,255,255));
        foreach(var snow in _fallingSnow){var radius=Math.Clamp(MathF.Sqrt(snow.Area/MathF.PI)*.45f,1.2f,4.5f)*snow.VisualScale;g.FillEllipse(snowBrush,snow.X-radius,snow.Y-radius,radius*2,radius*2);}
    }
    private bool SurfaceAtMouse(PointF mouse,out nint id,out float top)
    {
        foreach(var b in _props.Where(p=>!p.Falling&&p.Below is null&&p!=_dragProp))
        {
            var y=b.Support==0?Ground:_windowSurfaces.TryGetValue(b.Support,out var s)?s.Bounds.Top-_screen.Bounds.Top:float.NaN;
            if(Math.Abs(mouse.X-b.X)<b.Radius+8 && mouse.Y>=y-2*b.Radius-8 && mouse.Y<=y+6){id=b.Support;top=y;return true;}
        }
        foreach(var s in _windowSurfaces.Values)
        {
            var local=mouse.X+_screen.Bounds.Left-s.Bounds.Left;var y=s.Bounds.Top-_screen.Bounds.Top;
            if(local<0||local>=s.Bounds.Width)continue;
            var c=Math.Clamp((int)local/_columnWidth,0,s.Depth.Length-1);
            if(s.Visible[c]&&mouse.Y>=y-s.Depth[c]-14&&mouse.Y<=y+6){id=s.Handle;top=y;return true;}
            if(s.Bounds.Contains((int)mouse.X+_screen.Bounds.Left,(int)mouse.Y+_screen.Bounds.Top)){id=0;top=0;return false;}
        }
        id=0;top=Ground;return mouse.X>=0&&mouse.X<ClientSize.Width&&mouse.Y>=Ground-GetSnowDepth(mouse.X)-14&&mouse.Y<=Ground+6;
    }
    private void RollFromMouse(PointF mouse,PointF previous,bool buttonDown)
    {
        if(buttonDown || !_settings.SnowballsEnabled){_rollingBall=null;return;}
        var dx=mouse.X-previous.X;nint support;float top;
        var active=_rollingBall;
        var keep=active is not null&&_props.Contains(active)&&!active.Falling&&!active.Snowman&&!_props.Any(p=>p.Below==active);
        var activeTop=keep?(active!.Support==0?Ground:_windowSurfaces.TryGetValue(active.Support,out var activeSurface)?activeSurface.Bounds.Top-_screen.Bounds.Top:float.NaN):float.NaN;
        if(keep&&Math.Abs(mouse.Y-activeTop)<Math.Max(42,active!.Radius*2+12)&&Math.Abs(previous.X-active.X)<active.Radius+36){support=active.Support;top=activeTop;}
        else if(!SurfaceAtMouse(mouse,out support,out top)){_rollingBall=null;return;}
        if(Math.Abs(dx)<=.2f)return;
        if(!keep || active!.Support!=support || Math.Abs(active.X-previous.X)>=active.Radius+32)
        {
            active=_props.FirstOrDefault(p=>!p.Falling&&p.Below is null&&p.Support==support&&Math.Abs(p.X-mouse.X)<p.Radius+10);
            if(active is not null && (active.Snowman||_props.Any(p=>p.Below==active))){_rollingBall=null;return;}
            if(active is null)
            {
                var depth=_snowDepth;var left=0;
                if(support!=0){var s=_windowSurfaces[support];depth=s.Depth;left=s.Bounds.Left-_screen.Bounds.Left;}
                var c=(int)((mouse.X-left)/_columnWidth);
                if(c<0||c>=depth.Length||depth[c]<=1.5f){_rollingBall=null;return;}
                active=new SnowProp {X=mouse.X,Y=top-1.5f,Radius=3,Support=support};_props.Add(active);TrimProps();
            }
            _rollingBall=active;
        }
        var newX=support==0?Math.Clamp(mouse.X,active!.Radius,ClientSize.Width-active.Radius):Math.Clamp(mouse.X,_windowSurfaces[support].Bounds.Left-_screen.Bounds.Left-2,_windowSurfaces[support].Bounds.Right-_screen.Bounds.Left+2);
        RollOnSurface(active!,newX,support);active!.Y=top-active.Radius+1.5f;
        if(support!=0)
        {
            var s=_windowSurfaces[support];var left=s.Bounds.Left-_screen.Bounds.Left;var right=s.Bounds.Right-_screen.Bounds.Left;
            if(mouse.X<left+1||mouse.X>right-1){active.X=mouse.X<left+1?left-2:right+2;active.Falling=true;active.DropY=active.Y;active.VX=Math.Clamp(dx*20,-220,220)+(mouse.X<left+1?-45:45);active.Velocity=-8;active.Support=0;_rollingBall=null;}
        }
        SyncStacks();
    }
}
