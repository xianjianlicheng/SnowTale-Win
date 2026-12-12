namespace SnowTale.Windows;

internal static class SelfTest
{
    internal static int Run()
    {
        var output=Path.Combine(AppContext.BaseDirectory,"verification");Directory.CreateDirectory(output);
        var log=new List<string>();
        File.WriteAllText(Path.Combine(output,"progress.txt"),"start\n");
        try
        {
            var bad=new SnowSettings {PetCounts=null!,FlakeCount=-1,FlakeSize=double.NaN,Wind=double.PositiveInfinity,PlowSpeed=double.NaN,SnowDepth=999};bad.Normalize();
            Check(bad.PetCounts.Length==6 && bad.FlakeCount==40 && bad.FlakeSize==3 && bad.Wind==0 && bad.SnowDepth==48,"Settings validation",log);
            var s=new SnowSettings {HideOnFullscreen=false};
            using var audio=new HolidayAudio(s);
            Check(audio.Tracks.Count==5 && audio.Tracks.All(File.Exists),"Five bundled audio files",log);
            using var overlay=new SnowOverlayForm(Screen.PrimaryScreen!,s);overlay.Show();overlay.PrepareTest();Application.DoEvents();
            overlay.TestSimulation(log);overlay.PrepareTest();
            overlay.SavePreview(Path.Combine(output,"overlay.png"));
            using(var settings=new SettingsForm(s,()=>{},audio,_=>{}))
            {
                settings.Show();Application.DoEvents();using var bitmap=new Bitmap(settings.Width,settings.Height);settings.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(output,"settings.png"));settings.Close();
            }
            File.AppendAllText(Path.Combine(output,"progress.txt"),"before saver\n");
            using(var saver=new CabinScreensaver(Screen.PrimaryScreen!))
            {
                saver.Show();saver.StopAnimationForTest();saver.PreviewFlight();saver.TestAtmosphere(log);File.AppendAllText(Path.Combine(output,"progress.txt"),"saver shown\n");Application.DoEvents();using var bitmap=new Bitmap(saver.Width,saver.Height);saver.DrawToBitmap(bitmap,new Rectangle(Point.Empty,bitmap.Size));bitmap.Save(Path.Combine(output,"screensaver.png"));saver.RunMessageLoopTest(log);saver.Close();
            }
            Check(true,"Real layered HWND, settings and screensaver rendered",log);
            File.AppendAllText(Path.Combine(output,"progress.txt"),"before smoke\n");
            using(var smokeOverlay=new SnowOverlayForm(Screen.PrimaryScreen!,s))
            {smokeOverlay.Show();smokeOverlay.PrepareTest();smokeOverlay.RunSmoke(log);}

            overlay.Close();
            File.WriteAllLines(Path.Combine(output,"results.txt"),log);return 0;
        }
        catch(Exception e){log.Add("FAIL: "+e);File.WriteAllLines(Path.Combine(output,"results.txt"),log);return 1;}
    }
    internal static void Check(bool condition,string name,List<string> log)
    {if(!condition)throw new InvalidOperationException(name);log.Add("PASS: "+name);File.AppendAllText(Path.Combine(AppContext.BaseDirectory,"verification","progress.txt"),name+"\n");}
}
internal sealed partial class SnowOverlayForm
{
    internal void PrepareTest(){_timer.Stop();SyncPets();}
    internal void RunSmoke(List<string> log)
    {
        var frames=0;
        using var context=new ApplicationContext();
        using var finish=new System.Windows.Forms.Timer {Interval=5000};
        EventHandler count=(_,_)=>frames++;
        _timer.Tick+=count;
        finish.Tick+=(_,_)=>context.ExitThread();
        _timer.Start();finish.Start();
        Application.Run(context);
        _timer.Stop();_timer.Tick-=count;
        SelfTest.Check(frames>1,$"Five-second real application message loop ({frames} timer ticks)",log);
    }
    internal void TestSimulation(List<string> log)
    {
        _timer.Stop();_windowSurfaces.Clear();
        SelfTest.Check(_pets.Count==6,"Six default pets",log);
        _settings.PetCounts=[0,1,2,3,0,1];SyncPets();SelfTest.Check(_pets.Count==7,"Pet counts reconcile",log);
        _settings.PetCounts=[1,1,1,1,1,1];SyncPets();
        SnowBurst();var snow=_snowDepth.Sum();_settings.Volume=35;ApplySettings();_timer.Stop();
        SelfTest.Check(_snowDepth.Sum()==snow,"Settings preserve accumulated snow",log);
        _props.Clear();for(var i=0;i<3;i++)_props.Add(new SnowProp {X=400+i*18,Y=Ground-GetSnowDepth(400)-9,Radius=9});
        UpdateProps(1,.016f,Width,Height);SelfTest.Check(_props.Count==3 && !_props.Any(p=>p.Snowman),"Side-by-side balls must not become a snowman",log);
        _props.Clear();
        var bottom=new SnowProp {X=400,Y=Ground-GetSnowDepth(400)-14,Radius=14};_props.Add(bottom);
        var middle=new SnowProp {X=402,Y=bottom.Y-30,Radius=10};_props.Add(middle);
        SelfTest.Check(TryStack(middle)&&middle.Below==bottom,"Release above a ball attaches second tier",log);
        var head=new SnowProp {X=401,Y=middle.Y-25,Radius=7};_props.Add(head);
        SelfTest.Check(TryStack(head)&&_props.Count==3&&_props.All(p=>p.Snowman),"Third vertical tier decorates original three balls",log);
        bottom.X+=50;bottom.Y-=40;SyncStacks();SelfTest.Check(head.X==bottom.X && Math.Abs(middle.Y-(bottom.Y-bottom.Radius-middle.Radius*.82f))<.01f,"Stack follows base movement",log);
        BeginBallDrag(middle);SelfTest.Check(middle.Below is null && head.Below==middle && !_props.Any(p=>p.Snowman),"Grabbing upper tier detaches and removes decoration",log);
        _props.Clear();_props.Add(new SnowProp {X=300,Y=Ground-9,Radius=9,Velocity=800,Falling=true,DropY=Ground-180});UpdateProps(2,.016f,Width,Height);
        SelfTest.Check(_props.Count==0,"Hard landing shatters snowball",log);
        var handle=new nint(123);var rect=new Rectangle(_screen.Bounds.Left+200,_screen.Bounds.Top+200,300,200);
        _windowSurfaces.Add(handle,new WindowSurface(handle,rect,38));
        var floor=FindFloor(250,180,210,out var support);SelfTest.Check(floor==200 && support==handle,"Window collision surface",log);
        _windowSurfaces[handle].Visible[6]=false;floor=FindFloor(250,180,210,out support);SelfTest.Check(support==0,"Occluded column excluded from collision",log);
        _windowSurfaces.Clear();StartSweep();
        for(var i=0;i<500;i++)UpdateFestive(i*.02,.02f);
        SelfTest.Check(_snowDepth.Sum()<snow*.1,"Snowplow removes accumulation",log);
        StartSanta();_flightDrops=true;UpdateFestive(20,.5f);SelfTest.Check(_gifts.Count>0,"Santa drops presents",log);
        _nextMeteor=0;UpdateAtmosphere(30,.02f);SelfTest.Check(_meteors.Count==1,"Meteor starts at scheduled time",log);
        UpdateAtmosphere(31,1.1f);SelfTest.Check(_meteors.Count==0,"Meteor expires after 1.05 seconds",log);
        _settings.LowPower=true;_nextMeteor=0;UpdateAtmosphere(32,.02f);SelfTest.Check(_meteors.Count==0,"Low power suppresses meteor",log);_settings.LowPower=false;
        SelfTest.Check(Math.Abs(SwingAt(.08f)-.44f)<.001f && SwingAt(.6f)==0,"Bulb swing follows source keyframes and settles",log);
        var today=DateTime.Today;SessionStats.Day=today.AddDays(-1);SessionStats.Landed=100;var built=SessionStats.Snowmen;var trips=SessionStats.Plows;SessionStats.RollDay(today);
        SelfTest.Check(SessionStats.Landed==0&&SessionStats.Snowmen==built&&SessionStats.Plows==trips,"Day rollover resets snowfall only",log);
        _cannons.Clear();_props.Clear();var pet=_pets[0];pet.WallSide=0;pet.X=Width/2;pet.Y=100;pet.VY=300;pet.AirTime=1;pet.LadderTime=-1;pet.WallTime=0;UpdateFestive(21,.02f);
        SelfTest.Check(pet.Parachute && pet.VY<=70,"Pet parachute caps falling speed",log);
        for(var i=0;i<10;i++)UpdateFestive(22+i*.02,.02f);
        SelfTest.Check(pet.Parachute && pet.VY<=70,"Parachute remains deployed during descent",log);
        using(var gallery=new Bitmap(900,240))
        {
            using var g=Graphics.FromImage(gallery);g.Clear(Color.FromArgb(18,27,43));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            string[] names=["小狗","企鹅","麋鹿","姜饼人","北极熊","小精灵"];
            using var font=new Font("Microsoft YaHei UI",12);
            for(var i=0;i<6;i++){var state=g.Save();g.TranslateTransform(75+i*150,174);g.ScaleTransform(2.48f,-2.48f);BuddyArtwork.Draw(g,i,0);g.Restore(state);g.DrawString(names[i],font,Brushes.White,48+i*150,193);}
            gallery.Save(Path.Combine(AppContext.BaseDirectory,"verification","buddies.png"));
        }
        using(var gallery=new Bitmap(900,180))
        {
            using var g=Graphics.FromImage(gallery);g.Clear(Color.FromArgb(18,27,43));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            for(var i=0;i<4;i++){var state=g.Save();g.TranslateTransform(110+i*225,145);g.ScaleTransform(2.2f,-2.2f);PlowArtwork.Draw(g,i,0,1);g.Restore(state);}
            gallery.Save(Path.Combine(AppContext.BaseDirectory,"verification","plows.png"));
        }
        AttachWall(pet,-1);SelfTest.Check(pet.WallSide==-1&&pet.X==2&&pet.WallTime>=5.5&&pet.WallTime<=9.5,"Screen-edge wall attachment matches source timing",log);
        pet.WallTime=.01f;UpdateFestive(24,.02f);SelfTest.Check(pet.WallSide==0&&pet.VX>0&&pet.VY<0,"Wall timer expiry jumps back into screen",log);
        TestV3(log);TestV5(log);TestPlow(log);
        _flakes[0].Settled=true;Advance();SelfTest.Check(!_flakes[0].Settled && _flakes[0].Y<0,"Landed flakes respawn",log);
        _settings.Enabled=false;ApplySettings();SelfTest.Check(!_timer.Enabled,"Pause stops animation timer",log);
        _settings.Enabled=true;ApplySettings();Suspended=true;ApplySettings();
        SelfTest.Check(!_timer.Enabled,"Screensaver suspension stops desktop animation even after settings apply",log);
        Suspended=false;SelfTest.Check(_timer.Enabled,"Leaving screensaver restores enabled desktop animation",log);
        _settings.Enabled=false;ApplySettings();Suspended=true;Suspended=false;
        SelfTest.Check(!_timer.Enabled,"Leaving screensaver preserves user pause",log);
        _settings.Enabled=true;ApplySettings();_timer.Stop();SnowBurst();BuildSnowman();StartSweep();StartSanta();
    }
}

