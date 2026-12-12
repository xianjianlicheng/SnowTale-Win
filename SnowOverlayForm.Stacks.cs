namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm
{
    private SnowProp BaseOf(SnowProp ball)
    {
        while(ball.Below is not null && _props.Contains(ball.Below))ball=ball.Below;
        return ball;
    }
    private List<SnowProp> StackFrom(SnowProp ball)
    {
        var result=new List<SnowProp>{ball};
        while(_props.FirstOrDefault(p=>p.Below==result[^1]) is { } above)result.Add(above);
        return result;
    }
    private void SyncStacks()
    {
        foreach(var bottom in _props.Where(p=>p.Below is null))
        {
            var stack=StackFrom(bottom);
            for(var i=1;i<stack.Count;i++){var b=stack[i];var under=stack[i-1];b.X=under.X;b.Y=under.Y-under.Radius-b.Radius*.82f;b.Velocity=0;b.VX=0;b.Support=under.Support;}
        }
    }
    private bool TryStack(SnowProp ball)
    {
        if(ball.Below is not null || _props.Any(p=>p.Below==ball))return false;
        var target=_props.Where(p=>p!=ball && p!=_dragProp && !p.Falling && p.Shooter is null && Math.Abs(p.Velocity)<1 && !_props.Any(above=>above.Below==p) && StackFrom(BaseOf(p)).Count<3)
            .Where(p=>Math.Abs(ball.X-p.X)<p.Radius*.9f+ball.Radius*.3f && p.Y-ball.Y>0 && p.Y-ball.Y<p.Radius+ball.Radius+30)
            .OrderBy(p=>Math.Abs(ball.X-p.X)).FirstOrDefault();
        if(target is null)return false;
        ball.Below=target;ball.Velocity=ball.VX=0;ball.Falling=false;
        var stack=StackFrom(BaseOf(ball));
        if(stack.Count==3){foreach(var part in stack)part.Snowman=true;SessionStats.Snowmen++;Burst(ball.X,ball.Y,12);}
        SyncStacks();return true;
    }
    private void BeginBallDrag(SnowProp ball)
    {
        if(ball.Below is not null)
        {
            foreach(var part in StackFrom(BaseOf(ball)))part.Snowman=false;
            ball.Below=null;
        }
        ball.Falling=false;ball.Support=0;
    }
    private void ReleaseBall(SnowProp ball)
    {
        if(TryStack(ball))return;
        ball.VX=Math.Clamp(ball.VX*.5f,-600,600);ball.Velocity=Math.Clamp(ball.Velocity*.5f,-400,400);
        ball.Falling=true;ball.DropY=ball.Y;
    }
    private void Shatter(SnowProp ball,float floor,nint support)
    {
        var root=BaseOf(ball);var stack=StackFrom(root);
        float[] depth=_snowDepth;float left=0;
        if(_windowSurfaces.TryGetValue(support,out var surface)){depth=surface.Depth;left=surface.Bounds.Left-_screen.Bounds.Left;}
        var center=(int)((root.X-left)/_columnWidth);var half=Math.Max(2,(int)(root.Radius*1.4f/_columnWidth));
        var area=MathF.PI*root.Radius*root.Radius*.7f/_columnWidth;
        for(var i=-half;i<=half;i++){var c=center+i;if(c>=0&&c<depth.Length)depth[c]=Math.Min(_settings.SnowDepth,depth[c]+area*(1-Math.Abs(i)/(float)(half+1))/(half+1));}
        foreach(var part in stack){Burst(part.X,part.Y,Math.Min(40,(int)(part.Radius*1.6f)));_props.Remove(part);}
    }
    private void DrawStackDecoration(Graphics g,SnowProp head,SnowProp body)
    {
        var r=head.Radius;var x=head.X;var y=head.Y;
        using var face=new SolidBrush(Color.FromArgb(20,20,20));
        foreach(var sign in new[]{-1,1})g.FillEllipse(face,x+sign*r*.3f-1,y-r*.22f-1,Math.Max(2,r*.18f),Math.Max(2,r*.18f));
        using var carrot=new SolidBrush(Color.FromArgb(245,133,33));g.FillPolygon(carrot,new PointF[]{new(x+r*.02f,y-r*.06f),new(x+r*.75f,y+r*.04f),new(x+r*.02f,y+r*.12f)});
        for(var i=0;i<5;i++){var a=MathF.PI*(1.2f+.15f*i);var size=Math.Max(1.4f,r*.1f);g.FillEllipse(face,x+MathF.Cos(a)*r*.42f-size/2,y-MathF.Sin(a)*r*.42f+r*.05f-size/2,size,size);}
        using var scarf=new SolidBrush(Color.FromArgb(209,41,46));g.FillRectangle(scarf,x-r*.85f,y+r*.68f,r*1.7f,r*.3f);g.FillRectangle(scarf,x+r*.3f,y+r*.85f,r*.28f,r*.7f);
        using var hat=new SolidBrush(Color.FromArgb(36,36,36));g.FillRectangle(hat,x-r*.775f,y-r*.99f,r*1.55f,Math.Max(2.2f,r*.22f));g.FillRectangle(hat,x-r*.5f,y-r*1.745f,r,r*.85f);g.FillRectangle(scarf,x-r*.51f,y-r*1.12f,r*1.02f,Math.Max(1.6f,r*.18f));
        var b=body.Radius;using var arm=new Pen(Color.FromArgb(107,71,41),Math.Max(1.2f,b*.09f));
        for(var i=0;i<3;i++)g.FillEllipse(face,body.X-1,body.Y-b*(.35f-.33f*i)-1,Math.Max(1.6f,b*.14f),Math.Max(1.6f,b*.14f));
        foreach(var sign in new[]{-1,1}){g.DrawLine(arm,body.X+sign*b*.85f,body.Y-b*.15f,body.X+sign*b*1.75f,body.Y-b*.65f);g.DrawLine(arm,body.X+sign*b*1.4f,body.Y-b*.45f,body.X+sign*b*1.55f,body.Y-b*.85f);}
    }
}
