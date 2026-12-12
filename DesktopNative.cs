using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace SnowTale.Windows;

internal static class DesktopNative
{
    [StructLayout(LayoutKind.Sequential)] internal struct Point { public int X, Y; public Point(int x, int y) { X=x; Y=y; } }
    [StructLayout(LayoutKind.Sequential)] internal struct Size { public int X, Y; public Size(int x, int y) { X=x; Y=y; } }
    [StructLayout(LayoutKind.Sequential, Pack=1)] internal struct Blend { public byte Op, Flags, Alpha, Format; }
    [StructLayout(LayoutKind.Sequential)] private struct Rect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct LastInput { public uint Size, Time; }
    [DllImport("user32.dll")] private static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] private static extern int ReleaseDC(nint hwnd,nint dc);
    [DllImport("gdi32.dll")] private static extern nint CreateCompatibleDC(nint dc);
    [DllImport("gdi32.dll")] private static extern nint SelectObject(nint dc,nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteObject(nint obj);
    [DllImport("gdi32.dll")] private static extern bool DeleteDC(nint dc);
    [DllImport("user32.dll", SetLastError=true)] private static extern bool UpdateLayeredWindow(nint hwnd,nint dst,ref Point point,ref Size size,nint src,ref Point source,uint key,ref Blend blend,uint flags);
    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd,out Rect rect);
    [DllImport("user32.dll", CharSet=CharSet.Unicode)] private static extern int GetClassName(nint hwnd,StringBuilder text,int max);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(nint hwnd,int attribute,out Rect rect,int size);
    [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] private static extern int GetWindowLong(nint hwnd,int index);
    [DllImport("user32.dll")] private static extern int SetWindowLong(nint hwnd,int index,int value);
    [DllImport("user32.dll")] private static extern bool GetLastInputInfo(ref LastInput input);
    internal static void ClickThrough(nint hwnd,bool through)
    {
        var style=GetWindowLong(hwnd,-20);
        var next=through ? style|0x20 : style&~0x20;
        if(next!=style) SetWindowLong(hwnd,-20,next);
    }
    internal static bool IsShell(nint hwnd)
    {
        var text=new StringBuilder(256); GetClassName(hwnd,text,256);
        return text.ToString() is "Progman" or "WorkerW" or "Shell_TrayWnd" or "Shell_SecondaryTrayWnd";
    }
    internal static bool VisibleFrame(nint hwnd,out Rectangle rect)
    {
        var ok=DwmGetWindowAttribute(hwnd,9,out var r,Marshal.SizeOf<Rect>())==0;
        rect=Rectangle.FromLTRB(r.Left,r.Top,r.Right,r.Bottom); return ok;
    }
    internal static bool IsFullscreen(Screen screen)
    {
        var hwnd=GetForegroundWindow();
        if(hwnd==0 || IsShell(hwnd) || !GetWindowRect(hwnd,out var r)) return false;
        var b=screen.Bounds;
        return r.Left<=b.Left && r.Top<=b.Top && r.Right>=b.Right && r.Bottom>=b.Bottom;
    }
    internal static uint IdleSeconds()
    {
        var input=new LastInput {Size=(uint)Marshal.SizeOf<LastInput>()};
        return GetLastInputInfo(ref input) ? unchecked((uint)Environment.TickCount-input.Time)/1000 : 0;
    }
    internal static void Present(Form form,Bitmap bitmap)
    {
        var dc=GetDC(0); var memory=CreateCompatibleDC(dc); var handle=bitmap.GetHbitmap(Color.FromArgb(0));
        var old=SelectObject(memory,handle);
        try
        {
            var p=new Point(form.Left,form.Top); var s=new Size(bitmap.Width,bitmap.Height); var origin=new Point(0,0);
            var blend=new Blend { Alpha=255,Format=1 };
            if(!UpdateLayeredWindow(form.Handle,dc,ref p,ref s,memory,ref origin,0,ref blend,2))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        finally { SelectObject(memory,old); DeleteObject(handle); DeleteDC(memory); ReleaseDC(0,dc); }
    }
    internal static bool StartupEnabled
    {
        get { using var key=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run"); return key?.GetValue("SnowTale") is string; }
        set
        {
            using var key=Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
            if(value) key.SetValue("SnowTale", "\""+Environment.ProcessPath+"\""); else key.DeleteValue("SnowTale",false);
        }
    }
}

internal static class SessionStats
{
    internal static int Landed, Snowmen, Plows;
    internal static DateTime Day=DateTime.Today;
    private static DateTime _lastSave=DateTime.UtcNow;
    private static string StatsFile=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"SnowTale","stats.json");
    private sealed record SavedStats(string Day,int Landed,int Snowmen,int Plows);
    internal static void RollDay(DateTime today)
    {
        if(Day.Date==today.Date)return;
        Day=today.Date;Landed=0;
    }
    internal static void Load()
    {
        try
        {
            var json=File.ReadAllText(StatsFile);
            if(json.TrimStart().StartsWith("["))
            {
                var values=System.Text.Json.JsonSerializer.Deserialize<int[]>(json);
                if(values?.Length==3){Landed=values[0];Snowmen=values[1];Plows=values[2];}
            }
            else
            {
                var saved=System.Text.Json.JsonSerializer.Deserialize<SavedStats>(json);
                if(saved is not null){Landed=saved.Landed;Snowmen=saved.Snowmen;Plows=saved.Plows;Day=DateTime.TryParseExact(saved.Day,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var day)?day:DateTime.Today;}
            }
            RollDay(DateTime.Today);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException) {}
    }
    internal static void FlushIfDue(){if((DateTime.UtcNow-_lastSave).TotalSeconds>=2.5){Save();_lastSave=DateTime.UtcNow;}}
    internal static void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StatsFile)!);
            File.WriteAllText(StatsFile+".tmp",System.Text.Json.JsonSerializer.Serialize(new SavedStats(Day.ToString("yyyy-MM-dd"),Landed,Snowmen,Plows)));
            File.Move(StatsFile+".tmp",StatsFile,true);
        }
        catch(Exception e) when(e is IOException or UnauthorizedAccessException) {}
    }
}
