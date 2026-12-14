using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agenda.Core;

public sealed record AppSettings
{
    public string ClientId { get; init; } = "";
    public string Tenant { get; init; } = "common";
    public DateOnly? DismissedOn { get; init; }

    [JsonIgnore]
    public bool IsConfigured => Guid.TryParse(ClientId, out var id) && id != Guid.Empty;

    public static bool IsValidTenant(string tenant) =>
        tenant is "common" or "organizations" or "consumers" || Guid.TryParse(tenant, out _);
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
        if (!AppSettings.IsValidTenant(settings.Tenant) ||
            (settings.ClientId.Length > 0 && !settings.IsConfigured))
            throw new JsonException("The saved Microsoft app ID or tenant is invalid. Correct settings.json before restarting.");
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
