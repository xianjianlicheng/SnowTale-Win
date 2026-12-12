namespace SnowTale.Windows;
internal sealed partial class SnowOverlayForm
{
    private void TestV5(List<string> log)
    {
        SnowballArtwork.Test(log,Path.Combine(AppContext.BaseDirectory,"verification"));
        _props.Clear();Array.Clear(_snowDepth);
        var rotationBall=new SnowProp {X=100,Y=100,Radius=10,RollAngle=0};_props.Add(rotationBall);
        RollOnSurface(rotationBall,110,0);SelfTest.Check(Math.Abs(rotationBall.RollAngle-1)<.001f,"Rolling by one radius rotates specks by one radian",log);
        RollOnSurface(rotationBall,100,0);SelfTest.Check(Math.Abs(rotationBall.RollAngle)<.001f,"Reverse rolling reverses surface rotation",log);
        _props.Clear();_windowSurfaces.Clear();_fallingSnow.Clear();_rollingBall=null;Array.Clear(_snowDepth);
        var upperId=new nint(501);var lowerId=new nint(502);
        WindowSurface Surface(nint id,int y)=>new(id,new Rectangle(_screen.Bounds.Left+200,_screen.Bounds.Top+y,400,160),50);
        var upper=Surface(upperId,180);var lower=Surface(lowerId,380);Array.Fill(upper.Depth,12);_windowSurfaces.Add(upperId,upper);_windowSurfaces.Add(lowerId,lower);
        RollFromMouse(new(260,178),new(255,178),false);var ball=_rollingBall;
        SelfTest.Check(ball is not null&&ball.Radius==3,"Mouse movement over snow creates source-sized 3px ball",log);
        var mass=upper.Depth.Sum();RollFromMouse(new(280,178),new(260,178),false);
        SelfTest.Check(ReferenceEquals(ball,_rollingBall)&&ball!.Radius>3&&upper.Depth.Sum()<mass,"Continuous mouse motion grows the same ball and removes pile snow",log);
        var radius=ball!.Radius;RollFromMouse(new(280,178),new(280,178),false);SelfTest.Check(ball.Radius==radius,"Stationary cursor neither creates nor grows snowball",log);
        RollFromMouse(new(290,180-ball.Radius),new(280,178),false);SelfTest.Check(ReferenceEquals(ball,_rollingBall),"Cursor over raised ball keeps rolling above thin snow band",log);
        ball.X=595;_rollingBall=ball;RollFromMouse(new(606,178),new(595,178),false);
        SelfTest.Check(ball.Falling&&ball.X==602&&ball.VX>0&&_rollingBall is null,"Rolling beyond window edge starts inertial fall",log);
        _props.Clear();Array.Fill(upper.Depth,12);var originalArea=upper.Depth.Sum()*_columnWidth;RemoveSurface(upperId);
        SelfTest.Check(!_windowSurfaces.ContainsKey(upperId)&&_fallingSnow.Count>20,"Window removal converts the whole pile into falling snow",log);
        SelfTest.Check(Math.Abs(_fallingSnow.Sum(c=>c.Area)-originalArea)<.1f,"Released clumps preserve source snow area before landing caps",log);
        for(var i=0;i<90;i++)StepFallingSnow(1/60f);
        SelfTest.Check(lower.Depth.Sum()>0&&_fallingSnow.Count==0,"Released snow falls and accumulates on lower window",log);
        upper=Surface(upperId,180);Array.Fill(upper.Depth,10);_windowSurfaces.Add(upperId,upper);
        UpdateSurface(upper,new Rectangle(upper.Bounds.Left+1,upper.Bounds.Top,400,160),.1f);
        SelfTest.Check(upper.Depth.Sum()==0&&_fallingSnow.Count>0,"Even one-pixel window movement releases snow as in source",log);
        SelfTest.Check(_fallingSnow.All(c=>c.Source==upperId&&c.SourceY==180),"Released clumps retain source window and release height",log);
        _fallingSnow.Clear();Array.Fill(upper.Depth,10);UpdateSurface(upper,new Rectangle(upper.Bounds.Left+100,upper.Bounds.Top+30,400,160),.1f);
        SelfTest.Check(_fallingSnow.Average(c=>c.VX)>400&&_fallingSnow.Average(c=>c.VY)>0,"Fast drag velocity becomes horizontal and vertical snow inertia",log);
        _fallingSnow.Clear();Array.Fill(upper.Depth,10);var oldTop=upper.Bounds.Top;UpdateSurface(upper,new Rectangle(upper.Bounds.Left,oldTop,200,160),.1f);
        SelfTest.Check(upper.Depth.Length==25&&upper.Depth.Sum()==0&&_fallingSnow.Count>0,"Window resize releases old pile before changing its columns",log);
        _fallingSnow.Clear();Array.Fill(upper.Depth,10);BuildSnowman();var baseBall=_props.First(p=>p.Below is null);foreach(var p in _props)p.Support=upperId;
        RemoveSurface(upperId);SelfTest.Check(baseBall.Falling&&StackFrom(baseBall).Count==3,"Closing supporting window drops intact snowman stack",log);
        _fallingSnow.Clear();Array.Fill(lower.Depth,0);_fallingSnow.Add(new FallingSnow{X=300,Y=350,VY=100,Area=80,Source=lowerId,SourceY=380});
        for(var i=0;i<120;i++)StepFallingSnow(1/60f);
        SelfTest.Check(lower.Depth.Sum()==0&&_snowDepth.Sum()>0,"Detached snow ignores its source and continues to ground",log);
        _fallingSnow.Clear();upper=Surface(upperId,180);Array.Fill(upper.Depth,8);_windowSurfaces[upperId]=upper;
        for(var i=0;i<900;i++)_fallingSnow.Add(new FallingSnow {X=-200,Y=100,Area=1});
        RemoveSurface(upperId);SelfTest.Check(_pendingSnow.Count==1&&_pendingSnow[0].Bounds.Top==_screen.Bounds.Top+180,"Full clump budget queues removed pile at original location",log);
        StepFallingSnow(.016f);StepFallingSnow(.016f);SelfTest.Check(_pendingSnow.Count==0&&_fallingSnow.Count>0&&_fallingSnow.All(f=>f.Source==upperId),"Queued pile releases when clump capacity returns",log);
        _pendingSnow.Clear();
        _windowSurfaces.Clear();_props.Clear();_fallingSnow.Clear();_rollingBall=null;Array.Clear(_snowDepth);
        RollFromMouse(new(200,Ground-2),new(190,Ground-2),false);SelfTest.Check(_props.Count==0,"Bare surface cannot create snowball",log);
    }
}
