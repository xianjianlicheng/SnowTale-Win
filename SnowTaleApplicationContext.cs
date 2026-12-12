using Microsoft.Win32;

namespace SnowTale.Windows;

internal sealed class SnowTaleApplicationContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly List<SnowOverlayForm> _overlays=[];
    private readonly List<CabinScreensaver> _savers=[];
    private readonly SnowSettings _settings;
    private readonly HolidayAudio _audio;
    private readonly System.Windows.Forms.Timer _idle=new(){Interval=1000};
    private SettingsForm? _settingsForm;
    private bool _exiting;
    internal SnowTaleApplicationContext()
    {
        _settings=SnowSettings.Load();_audio=new HolidayAudio(_settings);SessionStats.Load();
        _audio.Changed+=()=>{foreach(var o in _overlays)o.MusicPlaying=_audio.Playing;};
        var menu=new ContextMenuStrip();
        menu.Items.Add("设置…",null,(_,_)=>ShowSettings());menu.Items.Add("暂停 / 继续",null,(_,_)=>ToggleSnow());
        menu.Items.Add("铲雪车出发",null,(_,_)=>RunAction("sweep"));menu.Items.Add("圣诞雪橇",null,(_,_)=>RunAction("santa"));
        menu.Items.Add("木屋屏保",null,(_,_)=>StartScreensaver());menu.Items.Add(new ToolStripSeparator());menu.Items.Add("退出 SnowTale",null,(_,_)=>ExitThread());
        _tray=new NotifyIcon {Text="SnowTale · 冬日桌面",Icon=MakeIcon(),ContextMenuStrip=menu,Visible=true};
        _tray.MouseClick+=(_,e)=>{if(e.Button==MouseButtons.Left)ShowSettings();};
        CreateOverlays();SystemEvents.DisplaySettingsChanged+=DisplaySettingsChanged;
        _idle.Tick+=(_,_)=>{SessionStats.RollDay(DateTime.Today);SessionStats.FlushIfDue();if(_settings.IdleSeconds>0 && _savers.Count==0 && DesktopNative.IdleSeconds()>=_settings.IdleSeconds && !Screen.AllScreens.Any(DesktopNative.IsFullscreen))StartScreensaver();};_idle.Start();
    }
    private static Icon MakeIcon()
    {
        var path=Path.Combine(AppContext.BaseDirectory,"SnowTale.ico");return File.Exists(path)?new Icon(path):SystemIcons.Information;
    }
    private void CreateOverlays()
    {
        StopScreensaver();foreach(var o in _overlays)o.Close();_overlays.Clear();
        foreach(var screen in Screen.AllScreens){var o=new SnowOverlayForm(screen,_settings);_overlays.Add(o);o.Show();}
    }
    private void DisplaySettingsChanged(object? sender,EventArgs e)
    {
        if(_exiting)return;var dispatcher=_overlays.FirstOrDefault(f=>!f.IsDisposed&&f.IsHandleCreated);
        if(dispatcher is not null)try{dispatcher.BeginInvoke((Action)CreateOverlays);}catch(InvalidOperationException){}
    }
    internal void ShowSettings()
    {
        StopScreensaver();
        if(_settingsForm is null||_settingsForm.IsDisposed){_settingsForm=new SettingsForm(_settings,ApplySettings,_audio,RunAction);_settingsForm.FormClosed+=(_,_)=>_settingsForm=null;}
        _settingsForm.Show();_settingsForm.BringToFront();_settingsForm.Activate();
    }
    private void ToggleSnow(){_settings.Enabled=!_settings.Enabled;ApplySettings();_settingsForm?.SyncFromSettings();}
    private void ApplySettings(){_settings.Save();_audio.Apply();foreach(var o in _overlays)o.ApplySettings();}
    internal void RunAction(string action)
    {
        if(action=="screensaver"){StartScreensaver();return;}
        foreach(var o in _overlays)
            switch(action){case "sweep":o.StartSweep();break;case "santa":o.StartSanta();break;case "snowman":o.BuildSnowman();break;case "burst":o.SnowBurst();break;case "clear":o.ClearSnow();break;case "tree":o.AddTree();break;case "removeTrees":o.RemoveTrees();break;}
    }
    private void StartScreensaver()
    {
        if(_savers.Count>0)return;_settingsForm?.Hide();foreach(var o in _overlays){o.Suspended=true;o.ApplySettings();}
        foreach(var screen in Screen.AllScreens){var saver=new CabinScreensaver(screen,_settings.LowPower,()=>_audio.Playing?_audio.Status:"");saver.ExitRequested+=StopScreensaver;_savers.Add(saver);saver.Show();}
    }
    private void StopScreensaver()
    {
        foreach(var saver in _savers.ToArray())saver.Close();_savers.Clear();
        foreach(var o in _overlays){o.Suspended=false;if(!o.IsDisposed)o.ApplySettings();}
    }
    protected override void ExitThreadCore()
    {
        _exiting=true;SystemEvents.DisplaySettingsChanged-=DisplaySettingsChanged;_idle.Dispose();StopScreensaver();
        _settingsForm?.Close();foreach(var o in _overlays)o.Close();_audio.Dispose();SessionStats.Save();_tray.Visible=false;_tray.Icon?.Dispose();_tray.Dispose();base.ExitThreadCore();
    }
}
