namespace Tenure.Api.Common.Files;

/// <summary>
/// The built-in sample files shipped beside the API (04-security.md SEC-53, 08-self-hosting.md
/// HOST-66), found by key, each read once to detect its type.
/// </summary>
public static class SampleFiles
{
    private static readonly Lazy<IReadOnlyDictionary<string, SampleFile>> All = new(Load);

    public static IReadOnlyCollection<SampleFile> List() => All.Value.Values.ToList();

    public static SampleFile? Find(string key) => All.Value.GetValueOrDefault(key);

    private static Dictionary<string, SampleFile> Load()
    {
        var samples = new Dictionary<string, SampleFile>(StringComparer.Ordinal);
        var folder = DiskFileStore.SampleFolder;
        if (!Directory.Exists(folder))
        {
            return samples;
        }

        var head = new byte[16];
        foreach (var path in Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal))
        {
            using var stream = File.OpenRead(path);
            var read = stream.ReadAtLeast(head, head.Length, throwOnEndOfStream: false);
            if (FileContent.Detect(head.AsSpan(0, read)) is { } contentType)
            {
                var name = Path.GetFileName(path);
                var key = DiskFileStore.SamplePrefix + name;
                samples[key] = new SampleFile(key, name, contentType, stream.Length);
            }
        }

        return samples;
    }
}
