namespace SnowTale.Windows;
internal sealed partial class SnowOverlayForm
{
    private void TestV3(List<string> log)
    {
        _cannons.Clear();_props.Clear();_trees.Clear();_gifts.Clear();_prizes.Clear();_windowSurfaces.Clear();_pets.Clear();
        var shooter=new Pet {X=100,Y=400};var target=new Pet {X=350,Y=400};_pets.AddRange([shooter,target]);
        FireCannon(shooter);SelfTest.Check(_cannons.Count==1&&_props.Count==0,"Cannon waits for loading before spawning projectile",log);
        UpdateEvents(.49f);SelfTest.Check(_props.Count==0,"No projectile before 0.50-second fuse",log);
        UpdateEvents(.02f);var ball=_props.Single();var cannon=_cannons.Single();
        SelfTest.Check(ball.Shooter==shooter&&ball.Radius==10.5f,"Cannon projectile records shooter and original radius",log);
        var flight=Math.Clamp(Math.Abs(cannon.Target.X-ball.X)/480+.28f,.55f,.95f);
        var predictedY=ball.Y+ball.Velocity*flight+.5f*900*flight*flight;
        SelfTest.Check(Math.Abs(ball.X+ball.VX*flight-cannon.Target.X)<.01f&&Math.Abs(predictedY-cannon.Target.Y)<.01f,"Ballistic trajectory reaches selected target",log);
        ball.X=shooter.X;ball.Y=shooter.Y;SelfTest.Check(!HitProjectile(ball,new(shooter.X,shooter.Y),100),"Projectile cannot hit its own shooter",log);
        ball.X=target.X+60;ball.Y=target.Y;
        SelfTest.Check(HitProjectile(ball,new(target.X-60,target.Y),100)&&target.VY==-200&&!_props.Contains(ball),"Swept collision hits companion between frames",log);
        _props.Clear();BuildSnowman();var snowman=_props.First(p=>p.Below is null);ball=new SnowProp {X=snowman.X,Y=snowman.Y,Radius=10.5f,Shooter=shooter};_props.Add(ball);
        SelfTest.Check(HitProjectile(ball,new(ball.X,ball.Y),101)&&_props.Count==3&&_props.All(p=>!p.Snowman&&p.Below is null&&p.BurstOnLand),"Cannon breaks snowman into three falling parts",log);
        _props.Clear();var tree=new Tree {X=500,Y=500};_trees.Add(tree);ball=new SnowProp{X=500,Y=470,Radius=10.5f,Shooter=shooter};_props.Add(ball);
        SelfTest.Check(HitProjectile(ball,new(450,470),102)&&tree.Shake>0,"Projectile shakes tree and bursts",log);
        tree.Taps=0;TapTree(tree,110);TapTree(tree,111);var rings=_rings.Count;TapTree(tree,112);
        SelfTest.Check(_rings.Count==rings+1&&tree.Taps==0,"Three tree taps within interval create aurora ring",log);
        for(var i=0;i<4;i++)HangGift(tree,new Gift{Wave=1});SelfTest.Check(tree.Gifts==3,"Tree accepts at most three gifts per Santa wave",log);
        for(var i=0;i<3;i++)HangGift(tree,new Gift{Wave=2});for(var i=0;i<3;i++)HangGift(tree,new Gift{Wave=3});
        SelfTest.Check(tree.Gifts==9&&tree.ReleaseIn>0,"Nine gifts schedule delayed tree release",log);
        _gifts.Clear();UpdateEvents(.66f);SelfTest.Check(tree.Gifts==0&&_gifts.Count==9&&_gifts.All(g=>!g.CanHang),"Released tree gifts cannot immediately reattach",log);
        _props.Clear();_trees.Clear();Array.Fill(_snowDepth,10);
        var first=new SnowProp {X=100,Y=Ground-20,Radius=10};var second=new SnowProp {X=122,Y=Ground-20,Radius=10};var third=new SnowProp {X=144,Y=Ground-20,Radius=10};_props.AddRange([first,second,third]);
        var before=_snowDepth.Sum();RollOnSurface(first,115,0);
        SelfTest.Check(first.Radius>10&&_snowDepth.Sum()<before,"Rolling collects snow area and increases ball radius",log);
        SelfTest.Check(second.X>=first.X+first.Radius+second.Radius-.01f&&third.X>=second.X+second.Radius+third.Radius-.01f,"Rolling pushes a chain without overlapping balls",log);
        _props.Clear();_trees.Clear();_gifts.Clear();_cannons.Clear();_prizes.Clear();
        shooter.X=250;shooter.Y=Ground-20;target.X=450;target.Y=Ground-20;
        _gifts.Add(new Gift {X=shooter.X,Y=shooter.Y,CanHang=false});
        var previousAuto=_settings.AutoClear;var previousSanta=_settings.SantaEnabled;_settings.AutoClear=false;_settings.SantaEnabled=false;_santa=-1;
        shooter.NextAction=target.NextAction=double.MaxValue;
        UpdateFestive(120,.01f);SelfTest.Check(_prizes.Count==1&&shooter.Cheer>0&&_gifts.Count==0,"Companion unwraps gift into a prize and cheers",log);
        UpdateEvents(2.4f);SelfTest.Check(_prizes.Count==0,"Prize presentation expires and releases state",log);
        FireCannon(shooter);using(var frame=new Bitmap(Width,Height)){using var g=Graphics.FromImage(frame);DrawEvents(g);}
        SelfTest.Check(_cannons.Count==1,"New cannon can render at zero age",log);
        UpdateEvents(2.6f);SelfTest.Check(_cannons.Count==0,"Cannon disappears after recoil and smoke interval",log);
        _props.Clear();_dragProp=new SnowProp {X=100,Y=100,Radius=8};_props.Add(_dragProp);Capture=true;CancelInteraction();
        SelfTest.Check(_dragProp is null&&!Capture&&_props[0].Falling,"Cancel interaction releases capture and held snowball",log);
        _settings.AutoClear=previousAuto;_settings.SantaEnabled=previousSanta;
        _props.Clear();_cannons.Clear();SyncPets();_treePlacement=-1;SyncTrees();
        var f=_flakes[0];var x=f.X;var y=f.Y;ApplySettings();_timer.Stop();SelfTest.Check(ReferenceEquals(f,_flakes[0])&&f.X==x&&f.Y==y,"Unrelated settings preserve flake positions and identities",log);
        StartSanta();_santa=0;var start=SantaPosition();_santa=9;var end=SantaPosition();SelfTest.Check(Math.Abs(end.X-start.X)==ClientSize.Width+420,"Santa crosses full screen in either direction",log);
        using(var gallery=new Bitmap(1000,420))
        {
            using var g=Graphics.FromImage(gallery);g.Clear(Color.FromArgb(18,27,43));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var state=g.Save();g.TranslateTransform(420,190);g.ScaleTransform(2.2f,-2.2f);SantaArtwork.Draw(g,.3f);g.Restore(state);
            for(var i=0;i<4;i++){state=g.Save();g.TranslateTransform(350+i*85,330);g.ScaleTransform(2.5f,-2.5f);PrizeArtwork.Draw(g,i,1);g.Restore(state);}
            gallery.Save(Path.Combine(AppContext.BaseDirectory,"verification","santa-and-prizes.png"));
        }
        _santa=-1;ClearSnow();
    }
}
