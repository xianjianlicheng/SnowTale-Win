using System.Windows.Media;

namespace SnowTale.Windows;

internal sealed class HolidayAudio : IDisposable
{
    private readonly MediaPlayer _player=new();
    private readonly SnowSettings _settings;
    internal List<string> Tracks { get; }=[];
    internal int Index { get; private set; }
    internal bool Playing { get; private set; }
    internal string Status { get; private set; }="尚未播放";
    internal event Action? Changed;
    internal HolidayAudio(SnowSettings settings)
    {
        _settings=settings;
        var root=Path.Combine(AppContext.BaseDirectory,"assets","music");
        if(Directory.Exists(root)) Tracks.AddRange(Directory.GetFiles(root,"*.mp3").Order());
        Tracks.AddRange(settings.LocalMusic.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase));
        _player.MediaEnded+=(_,_)=>Next(1);
        _player.MediaOpened+=(_,_)=> {Status=Path.GetFileNameWithoutExtension(Tracks[Index]);Changed?.Invoke();};
        _player.MediaFailed+=(_,e)=>{Playing=false;Status="无法播放："+e.ErrorException.Message;Changed?.Invoke();};
        Apply();
    }
    internal void Apply()=>_player.Volume=_settings.Volume/100.0;
    internal void Select(int index) {if(index<0||index>=Tracks.Count)return;Index=index;Play();}
    internal void Toggle()
    {
        if(Playing){_player.Pause();Playing=false;Changed?.Invoke();}
        else if(_player.Source is not null){_player.Play();Playing=true;Changed?.Invoke();}
        else Play();
    }
    private void Play()
    {
        if(Tracks.Count==0){Status="未找到音乐，请导入本地歌曲";Changed?.Invoke();return;}
        try {_player.Open(new Uri(Tracks[Index]));_player.Play();Playing=true;Status=Path.GetFileNameWithoutExtension(Tracks[Index]);}
        catch(Exception ex) when(ex is IOException or NotSupportedException or ArgumentException){Playing=false;Status=ex.Message;}
        Changed?.Invoke();
    }
    internal void Next(int direction)
    {
        if(Tracks.Count==0)return;
        Index=_settings.Shuffle && Tracks.Count>1 ? (Index+Random.Shared.Next(1,Tracks.Count))%Tracks.Count : (Index+direction+Tracks.Count)%Tracks.Count;
        Play();
    }
    internal void Import(IEnumerable<string> paths)
    {
        foreach(var path in paths.Where(File.Exists))
            if(!Tracks.Contains(path,StringComparer.OrdinalIgnoreCase)){Tracks.Add(path);_settings.LocalMusic.Add(path);}
        _settings.Save();Changed?.Invoke();
    }
    internal static void PlayBell()
    {
        // Short, locally synthesized bell chord. Never accesses the network.
        _=Task.Run(()=>
        {
            const int rate=22050, count=rate;
            using var stream=new MemoryStream();using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))
            {
                w.Write("RIFF"u8);w.Write(36+count*2);w.Write("WAVEfmt "u8);w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(rate);w.Write(rate*2);w.Write((short)2);w.Write((short)16);w.Write("data"u8);w.Write(count*2);
                for(var i=0;i<count;i++){var t=i/(double)rate;var tone=(Math.Sin(t*2*Math.PI*659)+Math.Sin(t*2*Math.PI*831)+Math.Sin(t*2*Math.PI*988))/3;w.Write((short)(tone*Math.Exp(-5*t)*9000));}
            }
            stream.Position=0;using var player=new System.Media.SoundPlayer(stream);player.PlaySync();
        });
    }
    public void Dispose(){_player.Close();}
}
