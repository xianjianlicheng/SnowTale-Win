namespace SnowTale.Windows;

internal sealed class SettingsForm : Form
{
    private readonly SnowSettings _settings;
    private readonly Action _apply;
    private readonly HolidayAudio _audio;
    private readonly CheckBox _enabled;
    private readonly Label _musicStatus=new(){AutoSize=true,MaximumSize=new Size(450,0)};
    private readonly ComboBox _tracks=new(){Width=440,DropDownStyle=ComboBoxStyle.DropDownList};
    private bool _sync;
    private readonly System.Windows.Forms.Timer _statsTimer=new(){Interval=1000};
    private readonly Label _stats=new(){AutoSize=true};

    internal SettingsForm(SnowSettings settings,Action apply,HolidayAudio audio,Action<string> action)
    {
        _settings=settings;_apply=apply;_audio=audio;
        Text="SnowTale v5.5 · 冬日桌面";StartPosition=FormStartPosition.CenterScreen;MinimumSize=new Size(540,650);ClientSize=new Size(580,740);
        BackColor=Color.FromArgb(18,27,43);ForeColor=Color.FromArgb(225,235,247);Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        var root=new TableLayoutPanel {Dock=DockStyle.Fill,RowCount=3,ColumnCount=1,Padding=new Padding(20)};
        root.RowStyles.Add(new(SizeType.Absolute,90));root.RowStyles.Add(new(SizeType.Percent,100));root.RowStyles.Add(new(SizeType.Absolute,40));Controls.Add(root);
        var header=new FlowLayoutPanel {Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown};
        header.Controls.Add(new Label {Text="❄  SnowTale",AutoSize=true,Font=new Font("Segoe UI",25,FontStyle.Bold),ForeColor=Color.FromArgb(179,219,250)});
        header.Controls.Add(new Label {Text="把冬夜的温柔，留在你的桌面。",AutoSize=true,ForeColor=Color.LightSteelBlue});root.Controls.Add(header,0,0);
        var tabs=new TabControl {Dock=DockStyle.Fill};root.Controls.Add(tabs,0,1);
        FlowLayoutPanel Page(string name)
        {
            var tab=new TabPage(name){BackColor=BackColor,ForeColor=ForeColor,Padding=new Padding(12)};tabs.TabPages.Add(tab);
            var panel=new FlowLayoutPanel {Dock=DockStyle.Fill,AutoScroll=true,FlowDirection=FlowDirection.TopDown,WrapContents=false};tab.Controls.Add(panel);return panel;
        }
        var weather=Page("天气");Heading(weather,"飘雪与积雪");
        _enabled=Toggle(weather,"启用桌面飘雪",settings.Enabled,v=>settings.Enabled=v);
        Slider(weather,"雪量",40,950,settings.FlakeCount,v=>settings.FlakeCount=v);
        Slider(weather,"雪花大小",1,12,(int)settings.FlakeSize,v=>settings.FlakeSize=v);
        Slider(weather,"风向  ← 左 / 右 →",-120,120,(int)settings.Wind,v=>settings.Wind=v);
        Slider(weather,"积雪厚度",10,48,settings.SnowDepth,v=>settings.SnowDepth=v);
        Toggle(weather,"应用窗口顶部积雪",settings.SnowOnWindows,v=>settings.SnowOnWindows=v);
        Toggle(weather,"任务栏顶部积雪",settings.SnowOnTaskbar,v=>settings.SnowOnTaskbar=v);
        Toggle(weather,"雪球 / 雪人交互",settings.SnowballsEnabled,v=>settings.SnowballsEnabled=v);
        Note(weather,"划过积雪可滚雪球；按住 Shift 可更容易选中。拖动雪球或伙伴后松手抛出；将雪球从上方逐层放置，三层会合成雪人。普通桌面区域保持鼠标穿透。");
        Buttons(weather,("来场大雪",()=>action("burst")),("堆个雪人",()=>action("snowman")),("清空积雪",()=>action("clear")));
        var pets=Page("伙伴");Heading(pets,"圣诞伙伴团");
        Toggle(pets,"显示桌面伙伴",settings.PetsEnabled,v=>settings.PetsEnabled=v);
        var names=new[]{"小狗","企鹅","麋鹿","姜饼人","北极熊","小精灵"};
        for(var i=0;i<6;i++){var k=i;Number(pets,names[i],0,3,settings.PetCounts[k],v=>settings.PetCounts[k]=v);}
        Note(pets,"每种 0–3 只。点击伙伴召唤雪球大炮，装填后瞄准圣诞树、雪人或其他伙伴；拖拽高抛会打开降落伞，伙伴会沿边缘攀爬，也会搭起蝴蝶结云梯前往窗口。");
        var festive=Page("节庆");Heading(festive,"灯光、树与雪橇");
        Toggle(festive,"桌面 / 窗口彩灯串",settings.GarlandsEnabled,v=>settings.GarlandsEnabled=v);
        Choice(festive,"彩灯配色",["经典","暖光","冰晶","糖果"],settings.GarlandPalette,v=>settings.GarlandPalette=v);
        Slider(festive,"彩灯呼吸速度",0,100,(int)(settings.TwinkleSpeed*100),v=>settings.TwinkleSpeed=v/100.0);
        Toggle(festive,"圣诞树",settings.ChristmasTreesEnabled,v=>settings.ChristmasTreesEnabled=v);
        Choice(festive,"树的位置",["任务栏两侧","屏幕底部","两处同时"],settings.ChristmasTreePlacement,v=>settings.ChristmasTreePlacement=v);
        Buttons(festive,("添加圣诞树",()=>action("tree")),("移除额外树",()=>action("removeTrees")));
        Toggle(festive,"定时圣诞老人雪橇",settings.SantaEnabled,v=>settings.SantaEnabled=v);
        Toggle(festive,"雪橇到来时响铃",settings.JingleEnabled,v=>settings.JingleEnabled=v);
        Number(festive,"雪橇间隔（秒）",30,3600,settings.SantaSeconds,v=>settings.SantaSeconds=v);
        Buttons(festive,("雪橇现在出发",()=>action("santa")));
        Heading(festive,"铲雪车");
        Toggle(festive,"积雪满载 / 定时自动清扫",settings.AutoClear,v=>settings.AutoClear=v);
        Choice(festive,"车身涂装",["经典黄","圣诞红","姜饼糖","冰晶雪"],settings.PlowStyle,v=>settings.PlowStyle=v);
        Slider(festive,"速度（百分比）",50,220,(int)(settings.PlowSpeed*100),v=>settings.PlowSpeed=v/100.0);
        var intervals=new[]{60,180,300,600};Choice(festive,"定时间隔",["1 分钟","3 分钟","5 分钟","10 分钟"],Math.Max(0,Array.IndexOf(intervals,settings.SweepSeconds)),v=>settings.SweepSeconds=intervals[v]);
        Buttons(festive,("立即出车",()=>action("sweep")));
        var music=Page("音乐");Heading(music,"圣诞八音盒");music.Controls.Add(_tracks);music.Controls.Add(_musicStatus);
        Buttons(music,("上一首",()=>audio.Next(-1)),("播放 / 暂停",audio.Toggle),("下一首",()=>audio.Next(1)));
        Buttons(music,("导入本地音乐…",()=>
        {
            using var dialog=new OpenFileDialog {Filter="音频文件|*.mp3;*.m4a;*.wav",Multiselect=true};
            if(dialog.ShowDialog(this)==DialogResult.OK) audio.Import(dialog.FileNames);
        }));
        Slider(music,"音量",0,100,settings.Volume,v=>settings.Volume=v);
        Toggle(music,"随机播放",settings.Shuffle,v=>settings.Shuffle=v);
        Note(music,"内置 5 首原声音乐：Kevin MacLeod（incompetech.com）。许可 CC BY 4.0。软件不联网，导入的本地文件保留在原位置。");
        var credits=new LinkLabel {Text="音乐许可与作者署名",AutoSize=true,LinkColor=Color.LightSkyBlue};credits.LinkClicked+=(_,_)=>System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"THIRD-PARTY-NOTICES.txt")){UseShellExecute=true});music.Controls.Add(credits);
        audio.Changed+=AudioChanged;_tracks.SelectionChangeCommitted+=(_,_)=>audio.Select(_tracks.SelectedIndex);AudioChanged();
        var system=Page("系统");Heading(system,"屏保与运行方式");
        Buttons(system,("打开木屋屏保",()=>action("screensaver")));
        var idle=new[]{0,30,60,180,300,600};Choice(system,"空闲后启动屏保",["仅手动","30 秒","1 分钟","3 分钟","5 分钟","10 分钟"],Math.Max(0,Array.IndexOf(idle,settings.IdleSeconds)),v=>settings.IdleSeconds=idle[v]);
        Toggle(system,"全屏应用时隐藏特效",settings.HideOnFullscreen,v=>settings.HideOnFullscreen=v);
        Toggle(system,"省电模式（30 FPS / 最多 140 片雪）",settings.LowPower,v=>settings.LowPower=v);
        Toggle(system,"登录 Windows 时自动启动",DesktopNative.StartupEnabled,v=>DesktopNative.StartupEnabled=v);
        Heading(system,"今日落雪 / 累计统计");system.Controls.Add(_stats);
        _statsTimer.Tick+=(_,_)=>_stats.Text=$"今日落雪 {SessionStats.Landed:N0}  ·  雪人 {SessionStats.Snowmen}  ·  清扫 {SessionStats.Plows}";_statsTimer.Start();
        Note(system,"关闭设置后继续驻留托盘。托盘右键可暂停或退出。Windows 10 / 11；独占全屏、UAC 安全桌面不显示覆盖层。任务栏采用 Windows 原生位置，无法复制 macOS Dock 的液态玻璃材质。");
        var close=new Button {Text="收起面板",Dock=DockStyle.Right,Width=110,FlatStyle=FlatStyle.Flat};close.Click+=(_,_)=>Close();root.Controls.Add(close,0,2);CancelButton=close;
    }
    private void Apply(){if(_sync)return;try{_apply();}catch(Exception e) when(e is IOException or UnauthorizedAccessException){MessageBox.Show(this,e.Message,"无法保存设置");}}
    private static void Heading(FlowLayoutPanel p,string text)=>p.Controls.Add(new Label {Text=text,AutoSize=true,Margin=new Padding(0,12,0,12),Font=new Font("Microsoft YaHei UI",12,FontStyle.Bold),ForeColor=Color.LightSkyBlue});
    private static void Note(FlowLayoutPanel p,string text)=>p.Controls.Add(new Label {Text=text,AutoSize=true,MaximumSize=new Size(450,0),Margin=new Padding(0,14,0,14),ForeColor=Color.LightSteelBlue});
    private CheckBox Toggle(FlowLayoutPanel p,string text,bool value,Action<bool> set)
    {
        var c=new CheckBox {Text=text,Checked=value,AutoSize=true,Margin=new Padding(0,7,0,7)};p.Controls.Add(c);c.CheckedChanged+=(_,_)=>{if(_sync)return;set(c.Checked);Apply();};return c;
    }
    private void Slider(FlowLayoutPanel p,string name,int min,int max,int value,Action<int> set)
    {
        var label=new Label {Text=$"{name}  ·  {value}",AutoSize=true,Margin=new Padding(0,12,0,0)};p.Controls.Add(label);
        var bar=new TrackBar {Minimum=min,Maximum=max,Value=Math.Clamp(value,min,max),Width=440,Height=35,TickStyle=TickStyle.None,SmallChange=1,LargeChange=Math.Max(1,(max-min)/10)};p.Controls.Add(bar);
        bar.ValueChanged+=(_,_)=>{label.Text=$"{name}  ·  {bar.Value}";set(bar.Value);Apply();};
    }
    private void Number(FlowLayoutPanel p,string name,int min,int max,int value,Action<int> set)
    {
        var row=new FlowLayoutPanel {Width=445,Height=38};row.Controls.Add(new Label {Text=name,Width=290,Padding=new Padding(0,5,0,0)});
        var n=new NumericUpDown {Minimum=min,Maximum=max,Value=Math.Clamp(value,min,max),Width=85};row.Controls.Add(n);p.Controls.Add(row);n.ValueChanged+=(_,_)=>{set((int)n.Value);Apply();};
    }
    private void Choice(FlowLayoutPanel p,string name,string[] items,int value,Action<int> set)
    {
        var row=new FlowLayoutPanel {Width=445,Height=40};row.Controls.Add(new Label {Text=name,Width=190,Padding=new Padding(0,4,0,0)});
        var combo=new ComboBox {Width=220,DropDownStyle=ComboBoxStyle.DropDownList};combo.Items.AddRange(items);combo.SelectedIndex=Math.Clamp(value,0,items.Length-1);row.Controls.Add(combo);p.Controls.Add(row);combo.SelectedIndexChanged+=(_,_)=>{set(combo.SelectedIndex);Apply();};
    }
    private static void Buttons(FlowLayoutPanel p,params (string title,Action action)[] actions)
    {
        var row=new FlowLayoutPanel {Width=450,Height=44,Margin=new Padding(0,10,0,4)};
        foreach(var (title,action) in actions){var b=new Button {Text=title,AutoSize=true,FlatStyle=FlatStyle.Flat,Height=34,Padding=new Padding(6,0,6,0)};b.Click+=(_,_)=>action();row.Controls.Add(b);}p.Controls.Add(row);
    }
    private void AudioChanged()
    {
        if(IsDisposed)return;_tracks.Items.Clear();foreach(var path in _audio.Tracks)_tracks.Items.Add(Path.GetFileNameWithoutExtension(path));
        if(_tracks.Items.Count>0)_tracks.SelectedIndex=_audio.Index;
        _musicStatus.Text=(_audio.Playing?"正在播放 · ":"已暂停 · ")+_audio.Status;
    }
    public void SyncFromSettings(){_sync=true;_enabled.Checked=_settings.Enabled;_sync=false;}
    protected override void Dispose(bool disposing){if(disposing){_audio.Changed-=AudioChanged;_statsTimer.Dispose();}base.Dispose(disposing);}
}
