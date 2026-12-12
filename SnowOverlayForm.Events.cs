using System.Drawing.Drawing2D;
namespace SnowTale.Windows;

internal sealed partial class SnowOverlayForm
{
    private sealed class Cannon { public Pet Shooter=null!;public PointF Position,Target;public float Age,Direction,Angle;public bool Fired; }
    private readonly List<Cannon> _cannons=[];
    private readonly List<(PointF point,float age)> _rings=[];
    private readonly List<Prize> _prizes=[];
    private sealed class Prize { public float X,Y,Age; public int Kind; }
    private float _flightDirection=1,_flightHeight;
    private int _flightCount;
    private bool _flightDrops;
    private float _trailAccumulator;
    private PointF SantaPosition()
    {
        var u=Math.Clamp((float)_santa/9,0,1);var ease=u*u*(3-2*u);
        var x=_flightDirection>0?-210+(ClientSize.Width+420)*ease:ClientSize.Width+210-(ClientSize.Width+420)*ease;
        return new(x,_flightHeight-3-3*MathF.Sin((float)_santa*MathF.PI/.75f));
    }
    private void TapTree(Tree tree,double now)
    {
        tree.Taps=now-tree.LastTap<2.4?tree.Taps+1:1;tree.LastTap=now;tree.Shake=.34f;
        Burst(tree.X,tree.Y-46*tree.Scale,8,Color.LightPink);
        if(tree.Taps>=3){tree.Taps=0;_rings.Add((new(tree.X,tree.Y-46*tree.Scale),0));Burst(tree.X,tree.Y-46*tree.Scale,80,Color.Gold);}
    }
    private bool CanHangGift(Tree tree,Gift gift)=>gift.CanHang && tree.Gifts<9 && tree.ReleaseIn<=0 && (gift.Wave==0 || tree.LastWave!=gift.Wave || tree.InWave<3);
    private void HangGift(Tree tree,Gift gift)
    {
        if(!CanHangGift(tree,gift))return;
        if(gift.Wave>0){tree.InWave=tree.LastWave==gift.Wave?tree.InWave+1:1;tree.LastWave=gift.Wave;}
        tree.Gifts++;tree.Shake=.34f;
        if(tree.Gifts==9)tree.ReleaseIn=.65f;
    }
    private void UpdateEvents(float dt)
    {
        foreach(var cannon in _cannons.ToArray())
        {
            cannon.Age+=dt;
            if(!cannon.Fired && cannon.Age>=.5f)
            {
                cannon.Fired=true;var muzzle=new PointF(cannon.Position.X+cannon.Direction*MathF.Cos(cannon.Angle)*22,cannon.Position.Y-11-MathF.Sin(cannon.Angle)*22);
                var dx=cannon.Target.X-muzzle.X;var dy=cannon.Target.Y-muzzle.Y;var flight=Math.Clamp(Math.Abs(dx)/480+.28f,.55f,.95f);
                _props.Add(new SnowProp {X=muzzle.X,Y=muzzle.Y,Radius=10.5f,VX=dx/flight,Velocity=(dy-.5f*900*flight*flight)/flight,Shooter=cannon.Shooter,Falling=true,DropY=muzzle.Y});
                Burst(muzzle.X,muzzle.Y,18);TrimProps();
            }
            if(cannon.Age>=2.59f || !_pets.Contains(cannon.Shooter))_cannons.Remove(cannon);
        }
        for(var i=_rings.Count-1;i>=0;i--){var r=_rings[i];r.age+=dt;if(r.age>=.85f)_rings.RemoveAt(i);else _rings[i]=r;}
        foreach(var p in _prizes.ToArray()){p.Age+=dt;if(p.Age>=2.34f)_prizes.Remove(p);}
        foreach(var tree in _trees)
        {
            tree.Shake=Math.Max(0,tree.Shake-dt);
            tree.Scale+=(.84f*(1+tree.Gifts*.14f)-tree.Scale)*Math.Min(1,dt*7);
            if(tree.ReleaseIn>0)
            {
                tree.ReleaseIn-=dt;
                if(tree.ReleaseIn<=0)
                {
                    for(var i=0;i<tree.Gifts;i++)_gifts.Add(new Gift{X=tree.X+(i%3-1)*14*tree.Scale,Y=tree.Y-(20+i/3*15)*tree.Scale,VX=_random.Next(-95,96),VY=-_random.Next(90,176),Style=i%4,CanHang=false});
                    tree.Gifts=0;tree.Shake=.34f;Burst(tree.X,tree.Y-62*tree.Scale,24,Color.Gold);
                }
            }
        }
    }
    private static float SegmentDistance(PointF start,PointF end,PointF point)
    {
        var dx=end.X-start.X;var dy=end.Y-start.Y;var length=dx*dx+dy*dy;
        var u=length<.001f?0:Math.Clamp(((point.X-start.X)*dx+(point.Y-start.Y)*dy)/length,0,1);
        return MathF.Sqrt(MathF.Pow(point.X-start.X-u*dx,2)+MathF.Pow(point.Y-start.Y-u*dy,2));
    }
    private bool HitProjectile(SnowProp ball,PointF previous,double now)
    {
        if(ball.Shooter is null)return false;
        var point=new PointF(ball.X,ball.Y);
        var tree=_trees.FirstOrDefault(t=>SegmentDistance(previous,point,new(t.X,t.Y-35*t.Scale))<ball.Radius+24*t.Scale);
        if(tree is not null){TapTree(tree,now);Burst(ball.X,ball.Y,18);_props.Remove(ball);return true;}
        var snowman=_props.FirstOrDefault(p=>p!=ball && p.Snowman && SegmentDistance(previous,point,new(p.X,p.Y))<p.Radius+ball.Radius+4);
        if(snowman is not null)
        {
            foreach(var part in StackFrom(BaseOf(snowman))){part.Snowman=false;part.Below=null;part.Falling=true;part.DropY=part.Y;part.VX=_random.Next(-120,121);part.Velocity=-_random.Next(90,211);part.BurstOnLand=true;}
            _props.Remove(ball);Burst(ball.X,ball.Y,18);return true;
        }
        var pet=_pets.FirstOrDefault(p=>p!=ball.Shooter && p.WallSide==0 && p.VY==0 && now-p.LastHit>.7 && SegmentDistance(previous,point,new(p.X,p.Y))<ball.Radius+22);
        if(pet is not null){pet.VY=-200;pet.AirTime=0;pet.LastHit=now;Burst(pet.X,pet.Y-10,20,Color.Gold);_props.Remove(ball);return true;}
        return false;
    }
    private void TrimProps()
    {
        while(_props.Count>20)
        {
            var candidate=_props.FirstOrDefault(p=>!p.Snowman && p.Below is null && !_props.Any(a=>a.Below==p) && p!=_dragProp && p!=_rollingBall);
            if(candidate is null)break;_props.Remove(candidate);
        }
    }
    private void RollOnSurface(SnowProp ball,float newX,nint support,bool push=true)
    {
        var oldX=ball.X;var moved=newX-oldX;if(Math.Abs(moved)<.01f)return;
        float[] depth=_snowDepth;float left=0;bool[]? visible=null;
        if(_windowSurfaces.TryGetValue(support,out var surface)){depth=surface.Depth;left=surface.Bounds.Left-_screen.Bounds.Left;visible=surface.Visible;}
        var from=Math.Clamp((int)((Math.Min(oldX,newX)-ball.Radius*.8f-left)/_columnWidth),0,depth.Length-1);
        var to=Math.Clamp((int)((Math.Max(oldX,newX)+ball.Radius*.8f-left)/_columnWidth),0,depth.Length-1);
        var fraction=Math.Min(.6f,.6f*Math.Abs(moved)/(1.6f*ball.Radius));float collected=0;
        if(ball.Radius<28)for(var c=from;c<=to;c++)if(visible is null || visible[c]){var take=depth[c]*fraction;depth[c]-=take;collected+=take;}
        ball.Radius=Math.Min(28,MathF.Sqrt((MathF.PI*ball.Radius*ball.Radius+collected*_columnWidth*.8f)/MathF.PI));
        if(!ball.Snowman && !_props.Any(p=>p.Below==ball))ball.RollAngle+=moved/Math.Max(1,ball.Radius);
        ball.X=newX;ball.Support=support;
        if(push)
        {
            var direction=Math.Sign(moved);var pusher=ball;
            foreach(var other in _props.Where(p=>p!=ball && p.Below is null && p!=_dragProp && !p.Falling && p.Support==support && (p.X-oldX)*direction>0).OrderBy(p=>Math.Abs(p.X-oldX)).ToArray())
            {
                var need=pusher.X+direction*(pusher.Radius+other.Radius);if((need-other.X)*direction<=0)break;
                if(support!=0 && surfaceEdge(support,need)) {other.X=need;other.Falling=true;other.DropY=other.Y;other.VX=direction*140;other.Velocity=25;}
                else
                {
                    RollOnSurface(other,support==0?Math.Clamp(need,other.Radius,ClientSize.Width-other.Radius):need,support,false);
                    // Growth changes contact distance; place at the new tangent before pushing the next ball.
                    other.X=pusher.X+direction*(pusher.Radius+other.Radius);
                    if(support==0)other.X=Math.Clamp(other.X,other.Radius,ClientSize.Width-other.Radius);
                    else if(surfaceEdge(support,other.X)){other.Falling=true;other.DropY=other.Y;other.VX=direction*140;other.Velocity=25;}
                }
                pusher=other;
            }
        }
        bool surfaceEdge(nint id,float x)=>_windowSurfaces.TryGetValue(id,out var s)&&(x+_screen.Bounds.Left<s.Bounds.Left||x+_screen.Bounds.Left>s.Bounds.Right);
    }
    private void DrawEvents(Graphics g)
    {
        foreach(var r in _rings){var radius=16*(1+4.5f*r.age/.85f);using var pen=new Pen(Color.FromArgb((int)(224*(1-r.age/.85f)),92,245,199),3);g.DrawEllipse(pen,r.point.X-radius,r.point.Y-radius,radius*2,radius*2);}
        foreach(var c in _cannons)
        {
            var state=g.Save();var scale=Math.Max(.01f,Math.Min(1,c.Age/.14f)*Math.Min(1,(2.59f-c.Age)/.24f));g.TranslateTransform(c.Position.X,c.Position.Y);g.ScaleTransform(c.Direction*scale,-scale);
            var recoil=c.Age>.5f&&c.Age<.72f?4.5f*MathF.Sin((c.Age-.5f)/.22f*MathF.PI):0;
            using var gold=new SolidBrush(Color.FromArgb(250,204,71));using var red=new SolidBrush(Color.FromArgb(214,36,46));using var wood=new SolidBrush(Color.FromArgb(112,64,31));using var edge=new Pen(gold,1.4f);
            var barrel=g.Save();g.TranslateTransform(-recoil,11);g.RotateTransform(c.Angle*180/MathF.PI);g.FillEllipse(gold,-9.9f,-3.4f,6.8f,6.8f);g.FillRectangle(red,-5,-5.5f,24,11);g.DrawRectangle(edge,-5,-5.5f,24,11);g.FillRectangle(gold,17,-7,5,14);if(!c.Fired)g.FillEllipse(gold,-5.2f,4.8f,4.4f,4.4f);g.Restore(barrel);
            g.FillEllipse(wood,-8.5f,0,15,15);g.DrawEllipse(edge,-8.5f,0,15,15);g.FillEllipse(gold,-3.5f,5,5,5);g.Restore(state);
        }
        foreach(var p in _prizes)
        {
            var state=g.Save();var rise=38*(1-MathF.Pow(1-Math.Min(1,p.Age/.55f),2));g.TranslateTransform(p.X,p.Y-rise);var scale=.2f+.95f*Math.Min(1,p.Age/.25f);g.ScaleTransform(scale,-scale);g.RotateTransform(MathF.Sin(p.Age*MathF.PI/.18f)*.16f*180/MathF.PI);
            PrizeArtwork.Draw(g,p.Kind,Math.Clamp((2.34f-p.Age)/.35f,0,1));g.Restore(state);
        }
    }
}

