using System.Reflection;

namespace Agenda.App;

internal static class AppIcon
{
    private static readonly Lazy<byte[]?> Data = new(() =>
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico");
        if (stream is null)
            return null;
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return memory.ToArray();
    });

    public static Icon Load(Size size)
    {
        var data = Data.Value;
        return data is null ? (Icon)SystemIcons.Application.Clone() : new Icon(new MemoryStream(data), size);
    }
}
