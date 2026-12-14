using System.Text.Json;

namespace Agenda.Core;

public sealed record AppSettings
{
    public DateOnly? DismissedOn { get; init; }
    public TimeOnly StartTime { get; init; } = AgendaSchedule.DefaultStartTime;
}

public sealed class SettingsStore(string directory)
{
    private readonly string _path = Path.Combine(directory, "settings.json");

    public AppSettings Load()
    {
        if (!File.Exists(_path))
            return new();
        var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(_path),
            new JsonSerializerOptions { RespectNullableAnnotations = true })
            ?? throw new JsonException("Settings are empty.");
        return settings;
    }

    public void Save(AppSettings settings)
    {
        Directory.CreateDirectory(directory);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(settings,
            new JsonSerializerOptions { WriteIndented = true }));
        File.Move(temporary, _path, overwrite: true);
    }
}
