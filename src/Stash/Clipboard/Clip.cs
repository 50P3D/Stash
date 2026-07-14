using DataFormats = System.Windows.DataFormats;

namespace Stash.Clipboard;

/// <summary>
/// One captured clipboard entry: an opaque bag of every format that was on
/// the clipboard at capture time. Formats are stored exactly as the source
/// app provided them and are never parsed or interpreted — Stash just
/// carries them and hands them back out unchanged. v1 only reads the plain
/// text format, but HTML/RTF/bitmap/etc. ride along from day one so richer
/// clip types later need no rewrite.
/// </summary>
public sealed class Clip
{
    /// <summary>Max clips the pool will hold (pool arrives in a later slice).</summary>
    public const int PoolCapacity = 20;

    public DateTime CapturedAt { get; }

    /// <summary>Format name (e.g. "UnicodeText", "HTML Format") to raw data, as-is.</summary>
    public IReadOnlyDictionary<string, object> Formats { get; }

    /// <summary>Plain text content, or null if this clip has none.</summary>
    public string? PlainText =>
        Formats.TryGetValue(DataFormats.UnicodeText, out var text) ? text as string : null;

    private Clip(Dictionary<string, object> formats)
    {
        CapturedAt = DateTime.Now;
        Formats = formats;
    }

    /// <summary>
    /// Snapshots the current clipboard into a Clip. Returns null if the
    /// clipboard is empty or couldn't be read. Must run on the UI (STA) thread.
    /// </summary>
    public static Clip? Capture()
    {
        // Another app can hold the clipboard open for a moment right after
        // writing to it, so retry briefly instead of failing.
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var data = System.Windows.Clipboard.GetDataObject();
                if (data is null)
                    return null;

                var formats = new Dictionary<string, object>();
                foreach (var format in data.GetFormats(autoConvert: false))
                {
                    // Individual formats can fail (delayed rendering, cloud
                    // clipboard stubs). Skip those; keep everything readable.
                    try
                    {
                        if (data.GetData(format, autoConvert: false) is { } value)
                            formats[format] = value;
                    }
                    catch
                    {
                        // format unavailable — carry on with the rest
                    }
                }

                return formats.Count > 0 ? new Clip(formats) : null;
            }
            catch (System.Runtime.InteropServices.COMException)
            {
                Thread.Sleep(50);
            }
        }

        return null;
    }
}
