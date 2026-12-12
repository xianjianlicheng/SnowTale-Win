using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm
{
    private bool _suspended;
    internal bool Suspended
    {
        get=>_suspended;
        set
        {
            if(_suspended==value)return;_suspended=value;
            if(value){_timer.Stop();CancelInteraction();DesktopNative.ClickThrough(Handle,true);}
            else if(_settings.Enabled){_previousTime=_clock.Elapsed.TotalSeconds;_timer.Start();}
            Present();
        }
    }
    private bool _fullscreenHidden;
    private Bitmap? _frame;
    private readonly List<Pet> _pets=[];
    private readonly List<Spark> _sparks=[];
    private readonly List<Gift> _gifts=[];
    private readonly List<Plow> _plows=[];
    private SnowProp? _dragProp;
    private Pet? _dragPet;
    private Point _lastMouse;
    private bool _mouseDown;
    private double _nextSweep=180, _nextSanta=15, _santa=-1, _giftAt;
    private readonly List<Tree> _trees=[];
    private Tree? _dragTree;
    private int _treePlacement=-1;
    private sealed class Tree { public float X,Y,VY; public int Gifts,LastWave,InWave,Taps;public float Scale=.84f,Shake,ReleaseIn;public double LastTap=-100; public bool Extra; }
    internal void AddTree() {if(_trees.Count<20)_trees.Add(new Tree {X=ClientSize.Width*.5f,Y=Ground,Extra=true});}
    internal void RemoveTrees()=>_trees.RemoveAll(t=>t.Extra);
    private void SyncTrees()
    {
        if(!_settings.ChristmasTreesEnabled){_trees.Clear();_treePlacement=-1;return;}
        if(_treePlacement==_settings.ChristmasTreePlacement)return;
        _treePlacement=_settings.ChristmasTreePlacement;_trees.RemoveAll(t=>!t.Extra);
        if(_treePlacement is 0 or 2){_trees.Add(new Tree {X=38,Y=Ground});_trees.Add(new Tree {X=ClientSize.Width-38,Y=Ground});}
        if(_treePlacement is 1 or 2){_trees.Add(new Tree {X=ClientSize.Width*.27f,Y=ClientSize.Height});_trees.Add(new Tree {X=ClientSize.Width*.73f,Y=ClientSize.Height});}
    }
    private float _dragTravel;
    private SnowProp? _rollingBall;
    private int Ground => _settings.SnowOnTaskbar && _taskbarTop>0 ? _taskbarTop : ClientSize.Height;
    private static readonly Color[][] Palettes = [
        [Color.FromArgb(255,61,56),Color.FromArgb(255,199,71),Color.FromArgb(61,214,102),Color.FromArgb(255,230,173)],
        [Color.FromArgb(255,219,143),Color.FromArgb(255,184,77),Color.FromArgb(255,237,199)],
        [Color.FromArgb(158,224,255),Color.FromArgb(87,179,255),Color.FromArgb(240,250,255)],
        [Color.FromArgb(255,77,133),Color.FromArgb(82,235,184),Color.FromArgb(255,179,217),Color.FromArgb(250,245,255)]];
    private sealed class Pet
    {
        public int Kind; public float X,Y,VX,VY,Direction=1,AirTime,WallTime,WallDirection=1,LadderTime=-1;
        public int WallSide;
        public PointF LadderStart,LadderEnd;
        public double LastHit=-100;public float Cheer;public double NextAction; public bool Parachute; public nint Support;
    }
    private sealed class Spark { public float X,Y,VX,VY,Life=1; public Color Color=Color.White; }
    private sealed class Gift { public float X,Y,VY,VX; public int Style,Wave;public bool CanHang=true; public float Life=45; }
    private sealed class Plow { public float X,Y,VY,Scale=1,PreviousFront,EndX,BaseSpeed,WaveMass,WaveWidth,FallAge; public nint Surface; public bool Falling; }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e); SyncPets(); Present();
    }
    private void Present()
    {
        if(IsDisposed || !IsHandleCreated || ClientSize.Width<1 || ClientSize.Height<1) return;
        if(_frame is null || _frame.Size!=ClientSize)
        {
            _frame?.Dispose(); _frame=new Bitmap(ClientSize.Width,ClientSize.Height,PixelFormat.Format32bppPArgb);
        }
        using(var g=Graphics.FromImage(_frame))
        {
            g.Clear(Color.Transparent);
            OnPaint(new PaintEventArgs(g,ClientRectangle));
        }
        DesktopNative.Present(this,_frame);
    }
    internal void SavePreview(string path)
    {
        Present(); _frame?.Save(path,ImageFormat.Png);
    }
    internal void ClearSnow()
    {
        Array.Clear(_snowDepth); foreach(var s in _windowSurfaces.Values) Array.Clear(s.Depth);
        _pendingSnow.Clear();_fallingSnow.Clear();_props.Clear(); _gifts.Clear(); _sparks.Clear();_cannons.Clear();_prizes.Clear();_rings.Clear();CancelInteraction(); foreach(var tree in _trees)tree.Gifts=0; Present();
    }
    internal void BuildSnowman()
    {
        if(!_settings.SnowballsEnabled) return;
        var bottom=new SnowProp {X=ClientSize.Width*.5f,Y=Ground-GetSnowDepth(ClientSize.Width*.5f)-14,Radius=14,Snowman=true};
        var middle=new SnowProp {Radius=10,Below=bottom,Snowman=true};
        var head=new SnowProp {Radius=7,Below=middle,Snowman=true};
        _props.AddRange([bottom,middle,head]);SyncStacks();
        SessionStats.Snowmen++;
    }
    internal void SnowBurst()
    {
        for(var i=0;i<_snowDepth.Length;i++) _snowDepth[i]=Math.Min(_settings.SnowDepth,_snowDepth[i]+8);
        foreach(var s in _windowSurfaces.Values) for(var i=0;i<s.Depth.Length;i++) s.Depth[i]=Math.Min(_settings.SnowDepth,s.Depth[i]+8);
        Burst(ClientSize.Width/2,ClientSize.Height/2,50);
    }
    internal void StartSweep()
    {
        if(_plows.Count>0) return;
        AddPlow(0,0,ClientSize.Width,Ground,_settings.SnowOnTaskbar&&Ground<ClientSize.Height?.78f:1);
        foreach(var surface in _windowSurfaces.Values.Where(s=>s.Bounds.Width>100&&s.Depth.Any(d=>d>.4f)))
            AddPlow(surface.Handle,surface.Bounds.Left-_screen.Bounds.Left,surface.Bounds.Right-_screen.Bounds.Left,surface.Bounds.Top-_screen.Bounds.Top,.65f);
        _cleanupRunning=true;
        _nextSweep=_clock.Elapsed.TotalSeconds+_settings.SweepSeconds;
        SessionStats.Plows++;
    }
    internal void StartSanta()
    {
        _santa=0; _giftAt=.22;_flightCount++;
        _flightDirection=_random.Next(2)==0?1:-1;_flightHeight=ClientSize.Height*(.10f+(float)_random.NextDouble()*.12f);
        _flightDrops=_random.NextDouble()<.50+.48*Math.Pow(.74,_flightCount-1); _nextSanta=_clock.Elapsed.TotalSeconds+_settings.SantaSeconds;
        if(_settings.JingleEnabled && _screen.Primary) HolidayAudio.PlayBell();
    }
    private void SyncPets()
    {
        SyncTrees();
        if(!_settings.PetsEnabled) { _pets.Clear();_cannons.Clear();_dragPet=null; return; }
        for(var kind=0;kind<6;kind++)
        {
            var count=_settings.PetCounts[kind];
            while(_pets.Count(p=>p.Kind==kind)>count) _pets.Remove(_pets.Last(p=>p.Kind==kind));
            while(_pets.Count(p=>p.Kind==kind)<count)
                _pets.Add(new Pet {Kind=kind,X=60+_random.Next(Math.Max(1,ClientSize.Width-120)),Y=Ground-20,Direction=_random.Next(2)==0?-1:1,NextAction=_clock.Elapsed.TotalSeconds+5+_random.Next(12)});
        }
        if(_dragPet is not null && !_pets.Contains(_dragPet))CancelInteraction();
        _nextSweep=Math.Min(_nextSweep,_clock.Elapsed.TotalSeconds+_settings.SweepSeconds);
    }
    private float FindFloor(float x,float oldBottom,float bottom,out nint support)
    {
        support=0; float floor=Ground-GetSnowDepth(x);
        foreach(var s in _windowSurfaces.Values)
        {
            var local=x+_screen.Bounds.Left-s.Bounds.Left;
            if(local<0 || local>=s.Bounds.Width) continue;
            var col=Math.Clamp((int)local/_columnWidth,0,s.Depth.Length-1);
            if(!s.Visible[col]) continue;
            var top=s.Bounds.Top-_screen.Bounds.Top-s.Depth[col];
            if(oldBottom<=top+5 && bottom>=top && top<floor) { floor=top; support=s.Handle; }
        }
        return floor;
    }
    private void Burst(float x,float y,int count,Color? color=null)
    {
        for(var i=0;i<count && _sparks.Count<500;i++)
            _sparks.Add(new Spark {X=x,Y=y,VX=_random.Next(-160,161),VY=_random.Next(-200,30),Life=.6f+(float)_random.NextDouble(),Color=color??Color.White});
    }
    private void UpdateInteraction(float dt)
    {
        var mouse=PointToClient(Cursor.Position);
        if(Application.OpenForms.Cast<Form>().Any(f=>f is SettingsForm && f.Visible && f.Bounds.Contains(Cursor.Position)))
        {CancelInteraction();DesktopNative.ClickThrough(Handle,true);_lastMouse=mouse;return;}
        var down=(DesktopNative.GetAsyncKeyState(1)&0x8000)!=0;
        var inside=ClientRectangle.Contains(mouse);
        var hoverPet=_pets.LastOrDefault(p=>Math.Abs(mouse.X-p.X)<22 && Math.Abs(mouse.Y-p.Y)<28);
        var hoverProp=_props.LastOrDefault(p=>Math.Abs(mouse.X-p.X)<Math.Max(15,p.Radius) && mouse.Y>p.Y-p.Radius && mouse.Y<p.Y+p.Radius+5);
        var hoverTree=_trees.LastOrDefault(t=>Math.Abs(mouse.X-t.X)<35*t.Scale && mouse.Y>t.Y-85*t.Scale && mouse.Y<t.Y);
        var snowFloor=FindFloor(mouse.X,mouse.Y-20,mouse.Y+20,out var snowSupport);
        var overSnow=inside && _settings.SnowballsEnabled && Math.Abs(mouse.Y-snowFloor)<16;
        if(_lastMouse!=Point.Empty)RollFromMouse(mouse,_lastMouse,down);
        var shift=(DesktopNative.GetAsyncKeyState(0x10)&0x8000)!=0;
        DesktopNative.ClickThrough(Handle,!inside || (!(shift && overSnow) && hoverPet is null && hoverProp is null && hoverTree is null && _dragTree is null && _dragPet is null && _dragProp is null));
        if(down && !_mouseDown && inside)
        {
            _dragPet=hoverPet; _dragProp=hoverPet is null?hoverProp:null; _dragTree=hoverPet is null && hoverProp is null?hoverTree:null; _dragTravel=0;
            if(_dragProp is not null)BeginBallDrag(_dragProp);
            if(_dragPet is not null) { _dragPet.WallSide=0;_dragPet.WallTime=0; _dragPet.LadderTime=-1; }
            if(shift && _dragTree is null && _dragPet is null && _dragProp is null && _settings.SnowballsEnabled)
            {
                var floor=FindFloor(mouse.X,mouse.Y-15,mouse.Y+15,out var support);
                if(Math.Abs(floor-mouse.Y)<22)
                {
                    _dragProp=new SnowProp {X=mouse.X,Y=mouse.Y,Radius=5,Support=support};
                    _props.Add(_dragProp);
                    TrimProps();
                }
            }
            if(_dragTree is not null || _dragProp is not null || _dragPet is not null) Capture=true;
        }
        if(down && (_dragTree is not null || _dragProp is not null || _dragPet is not null))
        {
            var vx=Math.Clamp((mouse.X-_lastMouse.X)/Math.Max(.01f,dt),-1500,1500);
            var vy=Math.Clamp((mouse.Y-_lastMouse.Y)/Math.Max(.01f,dt),-1500,1500);
            _dragTravel+=Math.Abs(mouse.X-_lastMouse.X)+Math.Abs(mouse.Y-_lastMouse.Y);
            if(_dragTree is { } tree) {tree.X=mouse.X;tree.Y=mouse.Y+30;tree.VY=0;}
            if(_dragPet is { } p) {p.X=mouse.X;p.Y=mouse.Y;p.VX=p.VX*.5f+vx*.5f;p.VY=p.VY*.5f+vy*.5f;p.Support=0;}
            if(_dragProp is { } b)
            {
                var oldBallX=b.X;
                var oldAngle=b.RollAngle;
                b.RollAngle+=(mouse.X-b.X)/Math.Max(1,b.Radius);
                b.X=mouse.X;b.Y=mouse.Y;b.VX=b.VX*.5f+vx*.5f;b.Velocity=b.Velocity*.5f+vy*.5f;b.Support=0;
                var floor=FindFloor(mouse.X,mouse.Y-30,mouse.Y+30,out var support);
                if(!b.Snowman && Math.Abs(floor-mouse.Y)<32)
                {
                    b.RollAngle=oldAngle;b.X=oldBallX;RollOnSurface(b,mouse.X,support);
                }
            }
        }
        if(!down && _mouseDown)
        {
            if(_dragPet is { } p)
            {
                if(_dragTravel<8) {Burst(p.X,p.Y,16,Color.LightPink); FireCannon(p);}
                if(p.X<36 || p.X>ClientSize.Width-36){AttachWall(p,p.X<ClientSize.Width/2?-1:1);}
                p.VX=Math.Clamp(p.VX*.62f,-950,950);p.VY=Math.Clamp(p.VY*.62f,-880,550);p.Parachute=false;p.AirTime=0;
            }
            if(_dragProp is not null)ReleaseBall(_dragProp);
            if(_dragTree is { } tree && _dragTravel<8)
            {
                TapTree(tree,_clock.Elapsed.TotalSeconds);
            }
            _dragTree=null;_dragPet=null; _dragProp=null; Capture=false;
        }
        SyncStacks();
        _mouseDown=down; _lastMouse=mouse;
    }
    private void AttachWall(Pet p,int side)
    {
        p.Parachute=false;p.LadderTime=-1;p.Support=0;p.VX=p.VY=0;p.WallSide=side;
        p.X=side<0?2:ClientSize.Width-2;p.Y=Math.Clamp(p.Y,90,Math.Max(90,ClientSize.Height-95));
        p.Direction=side<0?1:-1;p.WallTime=5.5f+(float)_random.NextDouble()*4;p.WallDirection=_random.Next(2)==0?-1:1;
        Burst(p.X,p.Y,8,Color.LightPink);
    }
    private void CancelInteraction()
    {
        if(_dragProp is not null && _props.Contains(_dragProp))ReleaseBall(_dragProp);
        _dragProp=null;_dragPet=null;_dragTree=null;_rollingBall=null;Capture=false;
        _mouseDown=(DesktopNative.GetAsyncKeyState(1)&0x8000)!=0;
    }
    private void FireCannon(Pet pet)
    {
        if(!_settings.SnowballsEnabled || _cannons.Any(c=>c.Shooter==pet))return;
        var targets=_trees.Select(t=>new PointF(t.X,t.Y-35*t.Scale))
            .Concat(_props.Where(b=>b.Snowman).Select(b=>new PointF(b.X,b.Y)))
            .Concat(_pets.Where(p=>p!=pet).Select(p=>new PointF(p.X,p.Y)))
            .Where(p=>Math.Abs(p.X-pet.X)>60).OrderBy(p=>Math.Abs(p.X-pet.X)).ToArray();
        var target=targets.FirstOrDefault(new PointF(Math.Clamp(pet.X+pet.Direction*250,30,ClientSize.Width-30),pet.Y));
        var direction=target.X>=pet.X?1:-1;pet.Direction=direction;
        var pos=new PointF(pet.X+direction*26,pet.Y+20);var dx=Math.Max(60,Math.Abs(target.X-pos.X));
        var dy=pos.Y-16-target.Y;var angle=Math.Clamp(MathF.Atan2(dy+dx*.42f,dx),.34f,.70f);
        _cannons.Add(new Cannon {Shooter=pet,Position=pos,Target=target,Direction=direction,Angle=angle});
        Burst(pos.X,pos.Y-16,8);
    }
    private void UpdateFestive(double now,float dt)
    {
        UpdateEvents(dt);
        if(_settings.AutoClear && (now>=_nextSweep || _snowDepth.Average()>_settings.SnowDepth*.8)) StartSweep();
        if(_settings.SantaEnabled && now>=_nextSanta && _santa<0) StartSanta();
        if(_santa>=0)
        {
            _santa+=dt;var point=SantaPosition();
            if(_flightDrops && _santa>=_giftAt)
            {
                _gifts.Add(new Gift {X=point.X-_flightDirection*70,Y=point.Y-8,VX=_flightDirection*30,VY=-35,Style=_random.Next(4),Wave=_flightCount});
                _giftAt=_santa+.45;
            }
            _trailAccumulator+=dt;
            if(_trailAccumulator>=.09f){_trailAccumulator=0;Burst(point.X-_flightDirection*80,point.Y+18,1,Color.Gold);}
            if(_santa>9) _santa=-1;
        }
        foreach(var gift in _gifts.ToArray())
        {
            var prev=gift.Y+7; gift.VY+=400*dt; gift.Y+=gift.VY*dt;gift.X+=gift.VX*dt;gift.Life-=dt;
            var floor=FindFloor(gift.X,prev,gift.Y+7,out _);
            if(gift.Y+7>=floor) {gift.Y=floor-7;gift.VY=0;}
            var tree=_trees.FirstOrDefault(t=>Math.Abs(t.X-gift.X)<45 && Math.Abs(t.Y-gift.Y)<100);
            if(tree is not null && CanHangGift(tree,gift))
            {HangGift(tree,gift);_gifts.Remove(gift);}
            else if(gift.Life<0)_gifts.Remove(gift);
            else if(_pets.FirstOrDefault(p=>Math.Abs(p.X-gift.X)<22 && Math.Abs(p.Y-gift.Y)<32) is { } receiver)
            {
                _prizes.Add(new Prize {X=gift.X,Y=gift.Y-10,Kind=_random.Next(4)});receiver.Cheer=1.65f;
                Burst(gift.X,gift.Y,16,Color.LightPink);_gifts.Remove(gift);
            }
        }
        foreach(var tree in _trees)
        {
            if(tree==_dragTree)continue;
            var old=tree.Y;tree.VY+=500*dt;tree.Y+=tree.VY*dt;
            var floor=FindFloor(tree.X,old,tree.Y,out _);
            // Trees placed below the taskbar stay on the screen floor.
            if(old>Ground+5)floor=ClientSize.Height;
            if(tree.Y>=floor){tree.Y=floor;tree.VY=0;}
        }
        foreach(var spark in _sparks.ToArray())
        {spark.Life-=dt;spark.X+=spark.VX*dt;spark.Y+=spark.VY*dt;spark.VY+=320*dt;if(spark.Life<=0)_sparks.Remove(spark);}
        UpdatePlows(dt);
        foreach(var p in _pets)
        {
            p.Cheer=Math.Max(0,p.Cheer-dt);
            if(p==_dragPet) continue;
            if(p.LadderTime>=0)
            {
                p.LadderTime+=dt/2;
                var u=Math.Min(1,p.LadderTime);p.X=p.LadderStart.X+(p.LadderEnd.X-p.LadderStart.X)*u;p.Y=p.LadderStart.Y+(p.LadderEnd.Y-p.LadderStart.Y)*u;
                if(u>=1) {p.LadderTime=-1;p.VY=0;}
                continue;
            }
            if(p.WallSide!=0)
            {
                p.WallTime-=dt;p.X=p.WallSide<0?2:ClientSize.Width-2;p.Y+=p.WallDirection*20*dt;
                if(p.Y<90){p.Y=90;p.WallDirection=1;}else if(p.Y>ClientSize.Height-95){p.Y=ClientSize.Height-95;p.WallDirection=-1;}
                if(p.WallTime<=0){p.Direction=-p.WallSide;p.WallSide=0;p.VX=p.Direction*100;p.VY=-100;}
                continue;
            }
            DodgePlow(p);
            var old=p.Y+20;p.AirTime+=dt;
            p.Parachute=p.Parachute || (p.AirTime> .65 && p.VY>180);
            p.VY=Math.Min(p.Parachute?70:900,p.VY+700*dt);
            p.X+=(p.VX+(p.Cheer>0 || _cannons.Any(c=>c.Shooter==p)?0:p.Direction*22))*dt;p.Y+=p.VY*dt;p.VX*=MathF.Pow(.4f,dt);
            var floor=FindFloor(p.X,old,p.Y+20,out var support);
            if(p.Y+20>=floor && p.VY>=0) {p.Y=floor-20;p.VY=0;p.AirTime=0;p.Parachute=false;p.Support=support;}
            if(p.X<2||p.X>ClientSize.Width-2) AttachWall(p,p.X<ClientSize.Width/2?-1:1);
            if(now>=p.NextAction)
            {
                p.NextAction=now+8+_random.Next(15);
                var target=_windowSurfaces.Values.FirstOrDefault(s=>s.Bounds.Top-_screen.Bounds.Top>80 && s.Bounds.Top-_screen.Bounds.Top<p.Y-60 && Math.Abs(s.Bounds.Left-_screen.Bounds.Left+60-p.X)<400);
                if(target is not null && _random.Next(3)==0)
                {p.LadderStart=new(p.X,p.Y);p.LadderEnd=new(target.Bounds.Left-_screen.Bounds.Left+60,target.Bounds.Top-_screen.Bounds.Top-22);p.LadderTime=0;}
                else FireCannon(p);
            }
        }
    }
    private void DrawFestive(Graphics g)
    {
        DrawMeteors(g);
        DrawEvents(g);
        foreach(var spark in _sparks)
        {using var b=new SolidBrush(Color.FromArgb((int)(Math.Min(1,spark.Life)*230),spark.Color));g.FillEllipse(b,spark.X-2,spark.Y-2,4,4);}
        foreach(var gift in _gifts) DrawGift(g,gift.X,gift.Y,gift.Style);
        foreach(var plow in _plows) DrawPlow(g,plow);
        foreach(var pet in _pets) DrawPet(g,pet);
        if(_santa>=0){var point=SantaPosition();DrawSleigh(g,point.X,point.Y);}
    }
    private static void DrawGift(Graphics g,float x,float y,int style)
    {
        using var box=new SolidBrush(Palettes[0][style%4]);g.FillRectangle(box,x-8,y-7,16,14);
        using var ribbon=new Pen(Color.Gold,2);g.DrawLine(ribbon,x,y-7,x,y+7);g.DrawLine(ribbon,x-8,y-2,x+8,y-2);
        g.DrawEllipse(ribbon,x-6,y-12,6,5);g.DrawEllipse(ribbon,x,y-12,6,5);
    }
    private void DrawPlow(Graphics g,Plow p)
    {
        var state=g.Save();g.TranslateTransform(p.X,p.Y+(float)Math.Sin(_clock.Elapsed.TotalSeconds*Math.PI/.09)*.4f);
        if(p.Falling)g.RotateTransform(-p.FallAge/.72f*.96f*180/MathF.PI);
        var scale=p.Scale*(p.Falling?1-.45f*Math.Min(1,p.FallAge/.72f):1);
        g.ScaleTransform(-scale,-scale);PlowArtwork.Draw(g,_settings.PlowStyle,(float)_clock.Elapsed.TotalSeconds,(float)_settings.PlowSpeed);DrawSnowWave(g,p);g.Restore(state);
    }
    private void DrawPet(Graphics g,Pet p)
    {
        if(p.LadderTime>=0)
        {
            using var rope=new Pen(Color.Gold,2);using var bow=new SolidBrush(Color.Crimson);
            for(var side=-1;side<=1;side+=2) g.DrawLine(rope,p.LadderStart.X+side*12,p.LadderStart.Y+20,p.LadderEnd.X+side*12,p.LadderEnd.Y+20);
            for(var i=0;i<=12;i++) {var u=i/12f;var x=p.LadderStart.X+(p.LadderEnd.X-p.LadderStart.X)*u;var y=p.LadderStart.Y+(p.LadderEnd.Y-p.LadderStart.Y)*u+20;g.DrawLine(rope,x-12,y,x+12,y);g.FillEllipse(bow,x-16,y-4,7,7);}
        }
        if(p.Parachute)
        {
            using var canopy=new SolidBrush(Color.Crimson);g.FillPie(canopy,p.X-35,p.Y-85,70,42,180,180);
            using var line=new Pen(Color.Wheat,1);g.DrawLine(line,p.X-35,p.Y-64,p.X,p.Y-8);g.DrawLine(line,p.X+35,p.Y-64,p.X,p.Y-8);
        }
        var state=g.Save();g.TranslateTransform(p.X,p.Y);
        if(p.WallSide!=0)g.RotateTransform(p.WallSide<0?90:-90);
        if(p==_dragPet) {var stretch=Math.Min(.25f,Math.Abs(p.VX)/2500);g.ScaleTransform(1+stretch,1-stretch);}
        var bounce=p.Cheer>0?-Math.Abs(MathF.Sin((1.65f-p.Cheer)*MathF.PI/.32f))*18:(float)Math.Sin(_clock.Elapsed.TotalSeconds*7+p.Kind)*1.5f;g.TranslateTransform(0,bounce);
        g.TranslateTransform(0,20);
        g.ScaleTransform(1.24f*p.Direction,-1.24f);
        BuddyArtwork.Draw(g,p.Kind,(float)_clock.Elapsed.TotalSeconds);
        g.Restore(state);
    }
    private void DrawSleigh(Graphics g,float x,float y)
    {
        var state=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(.76f*_flightDirection,-.76f);
        SantaArtwork.Draw(g,(float)_santa);g.Restore(state);
    }
}
