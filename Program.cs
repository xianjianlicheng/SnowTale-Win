using System.Diagnostics;

namespace SnowTale.Windows;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if(args.Contains("--self-test")){Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);Environment.ExitCode=SelfTest.Run();return;}
        using var mutex=new Mutex(true,@"Local\SnowTale.Windows.Desktop",out var created);
        if(!created)return;
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException+=(_,e)=>LogError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException+=(_,e)=>LogError(e.ExceptionObject as Exception??new Exception(e.ExceptionObject.ToString()));
        using var app=new SnowTaleApplicationContext();
        if(args.Contains("--settings"))app.ShowSettings();
        using var smokeExit=new System.Windows.Forms.Timer {Interval=6000};
        if(args.Contains("--smoke-test"))
        {
            app.ShowSettings();
            smokeExit.Tick+=(_,_)=>app.ExitThread();smokeExit.Start();
        }
        Application.Run(app);
    }
    private static void LogError(Exception error)
    {
        var folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SnowTale");
        Directory.CreateDirectory(folder);File.AppendAllText(Path.Combine(folder,"error.log"),DateTime.Now+" "+error+Environment.NewLine);
        MessageBox.Show("SnowTale 遇到错误，详情已写入："+Path.Combine(folder,"error.log"),"SnowTale");
        Application.Exit();
    }
}
