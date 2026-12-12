using System.Text.Json;

namespace SnowTale.Windows;

internal sealed class SnowSettings
{
    public bool Enabled { get; set; } = true;
    public int FlakeCount { get; set; } = 260;
    public double FlakeSize { get; set; } = 3.0;
    public double Wind { get; set; } = 0;
    public bool LowPower { get; set; }
    public bool GarlandsEnabled { get; set; } = true;
    public bool ChristmasTreesEnabled { get; set; } = true;
    // 0 taskbar ends, 1 screen bottom ends, 2 both.
    public int ChristmasTreePlacement { get; set; } = 2;
    public int SnowDepth { get; set; } = 24;
    public bool SnowOnWindows { get; set; } = true;
    public bool SnowOnTaskbar { get; set; } = true;
    public bool SnowballsEnabled { get; set; } = true;
    public bool PetsEnabled { get; set; } = true;
    public int[] PetCounts { get; set; } = [1, 1, 1, 1, 1, 1];
    public bool AutoClear { get; set; } = true;
    public int PlowStyle { get; set; }
    public double PlowSpeed { get; set; } = 1;
    public int SweepSeconds { get; set; } = 180;
    public int GarlandPalette { get; set; }
    public double TwinkleSpeed { get; set; } = .45;
    public bool HideOnFullscreen { get; set; } = true;
    public bool SantaEnabled { get; set; } = true;
    public bool JingleEnabled { get; set; }
    public int SantaSeconds { get; set; } = 600;
    public int IdleSeconds { get; set; }
    public int Volume { get; set; } = 68;
    public bool Shuffle { get; set; }
    public List<string> LocalMusic { get; set; } = [];

    public void Normalize()
    {
        FlakeCount = Math.Clamp(FlakeCount, 40, 950);
        FlakeSize = double.IsFinite(FlakeSize) ? Math.Clamp(FlakeSize, 1, 12) : 3;
        Wind = double.IsFinite(Wind) ? Math.Clamp(Wind, -120, 120) : 0;
        SnowDepth = Math.Clamp(SnowDepth, 10, 48);
        PetCounts = Enumerable.Range(0, 6).Select(i => Math.Clamp(PetCounts is not null && i < PetCounts.Length ? PetCounts[i] : 0, 0, 3)).ToArray();
        PlowStyle = Math.Clamp(PlowStyle, 0, 3);
        PlowSpeed = double.IsFinite(PlowSpeed) ? Math.Clamp(PlowSpeed, .5, 2.2) : 1;
        SweepSeconds = Math.Clamp(SweepSeconds, 60, 600);
        SantaSeconds = Math.Clamp(SantaSeconds, 30, 3600);
        GarlandPalette = Math.Clamp(GarlandPalette, 0, 3);
        ChristmasTreePlacement = Math.Clamp(ChristmasTreePlacement, 0, 2);
        TwinkleSpeed = double.IsFinite(TwinkleSpeed) ? Math.Clamp(TwinkleSpeed, 0, 1) : .45;
        IdleSeconds = Math.Clamp(IdleSeconds, 0, 3600);
        Volume = Math.Clamp(Volume, 0, 100);
        LocalMusic ??= [];
    }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "SnowTale", "settings.json");

    public static SnowSettings Load()
    {
        try
        {
            var loaded = JsonSerializer.Deserialize<SnowSettings>(File.ReadAllText(FilePath));
            if (loaded is not null)
            {
                loaded.Normalize();
                return loaded;
            }
        }
        catch (IOException) { }
        catch (JsonException) { }
        catch (UnauthorizedAccessException) { }
        return new SnowSettings();
    }

    public void Save()
    {
        var path = FilePath;
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        Normalize();
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }
}
