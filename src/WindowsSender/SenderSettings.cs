using System.Text.Json;

namespace SoundBridge;

internal sealed class SenderSettings
{
    public string LastAddress { get; set; } = "";
    public int Port { get; set; } = LinkProtocol.DefaultPort;

    private static string Folder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SoundBridge");
    private static string PathOnDisk => Path.Combine(Folder, "sender-settings.json");

    public static SenderSettings Load()
    {
        try { return JsonSerializer.Deserialize<SenderSettings>(File.ReadAllText(PathOnDisk)) ?? new(); }
        catch { return new(); }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(PathOnDisk, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
        }
    }
}
