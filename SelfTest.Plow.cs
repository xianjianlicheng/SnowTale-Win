namespace SnowTale.Windows;
internal sealed partial class SnowOverlayForm
{
    private void TestPlow(List<string> log)
    {
        _fallingSnow.Clear();SpraySnow(300,200,-200,-200,0,true);var spray=_fallingSnow.Single();
        SelfTest.Check(Math.Abs(spray.VisualScale-1.25f)<.001f&&Math.Abs(spray.VY+230)<.001f&&spray.Area==16,"Plow spray is 25 percent larger and 15 percent faster upward without changing snow mass",log);
        _fallingSnow.Clear();SpraySnow(300,200,-60,-30,0,false);var cascade=_fallingSnow.Single();
        SelfTest.Check(cascade.VisualScale==1&&cascade.VY==-30,"Settling edge cascade keeps original size and velocity",log);
        _fallingSnow.Clear();var originalWind=_settings.Wind;_settings.Wind=0;
        var drifting=new FallingSnow{X=700,Y=100,VX=-300,VY=-230,Area=16,Discard=true};_fallingSnow.Add(drifting);
        StepFallingSnow(.1f);
        SelfTest.Check(Math.Abs(drifting.VX+264)<.001f,"Snow spray horizontal momentum decays with original 1.2 damping",log);
        var plowPosition=742f-300f*.1f;
        for(var i=0;i<35;i++){StepFallingSnow(1/60f);plowPosition-=300f/60;}
        SelfTest.Check(drifting.X>plowPosition&&drifting.VX<0,"Snow starts forward but falls behind the moving plow",log);
        _fallingSnow.Clear();_settings.Wind=120;var windParticle=new FallingSnow{X=300,Y=100,Area=16};_fallingSnow.Add(windParticle);StepFallingSnow(.1f);
        SelfTest.Check(Math.Abs(windParticle.X-305.5f)<.001f,"Clump wind drift maps slider to source 55 pixels per second",log);
        _settings.Wind=originalWind;
        _plows.Clear();_fallingSnow.Clear();_windowSurfaces.Clear();_props.Clear();Array.Fill(_snowDepth,20);
        AddPlow(0,0,Width,Ground,1);var truck=_plows.Single();var originalX=truck.X;
        UpdatePlows(.1f);SelfTest.Check(truck.X<originalX,"Plow drives right to left",log);
        truck.X=500;truck.PreviousFront=458;truck.BaseSpeed=-200;UpdatePlows(.1f);
        SelfTest.Check(truck.WaveMass>0&&truck.WaveWidth>18,"Swept snow builds growing ridge ahead of blade",log);
        SelfTest.Check(_snowDepth[55]==0&&_snowDepth[30]==20,"Blade clears only crossed columns",log);
        SelfTest.Check(_fallingSnow.Any(f=>f.Discard&&f.VX<0&&f.VY<0),"Plow sprays forward snow that discards on landing",log);
        var pet=new Pet {X=truck.X-30,Y=truck.Y-20,Support=0};
        SelfTest.Check(DodgePlow(pet)&&pet.VY==-280,"Nearby grounded companion jumps with source velocity 280",log);
        SelfTest.Check(!DodgePlow(pet),"Airborne companion does not repeatedly restart jump",log);
        pet.VY=0;pet.Support=new nint(99);SelfTest.Check(!DodgePlow(pet),"Truck on different surface does not trigger jump",log);
        _plows.Clear();_fallingSnow.Clear();var id=new nint(900);var window=new WindowSurface(id,new Rectangle(_screen.Bounds.Left+200,_screen.Bounds.Top+200,400,160),50);Array.Fill(window.Depth,20);_windowSurfaces[id]=window;
        AddPlow(id,200,600,200,.65f);truck=_plows.Single();truck.X=230;truck.PreviousFront=220;truck.WaveMass=25;truck.BaseSpeed=-100;
        UpdatePlows(.05f);SelfTest.Check(_fallingSnow.Any(f=>!f.Discard&&f.Source==id)&&truck.WaveWidth<18,"Window edge sheds ridge into settling falling snow",log);
        truck.X=201;UpdatePlows(.02f);SelfTest.Check(truck.Falling&&truck.WaveMass==0,"Window truck tips off left edge and removes ridge",log);
        UpdatePlows(.73f);SelfTest.Check(!_plows.Contains(truck),"Falling truck ends after 0.72 seconds",log);
        _fallingSnow.Clear();_windowSurfaces.Clear();Array.Clear(_snowDepth);_fallingSnow.Add(new FallingSnow {X=300,Y=Ground-1,VY=100,Area=100,Discard=true});StepFallingSnow(.1f);
        SelfTest.Check(_fallingSnow.Count==0&&_snowDepth.Sum()==0,"Cleanup spray does not refill cleared snow",log);
        using(var preview=new Bitmap(800,260))
        {
            using var g=Graphics.FromImage(preview);g.Clear(Color.FromArgb(18,27,43));g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var state=g.Save();g.TranslateTransform(430,180);g.ScaleTransform(-2.5f,-2.5f);PlowArtwork.Draw(g,0,0,1);DrawSnowWave(g,new Plow {WaveMass=28,WaveWidth=60});g.Restore(state);
            preview.Save(Path.Combine(AppContext.BaseDirectory,"verification","plow-wave.png"));
        }
        _cleanupRunning=false;_cleanupGrace=0;
    }
}
