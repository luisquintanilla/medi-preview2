using System.Text;
using System.Text.RegularExpressions;

namespace SpikeKit;

/// <summary>
/// Collects result rows and writes them as Markdown. Everything written is passed through <see cref="Redact"/>.
/// </summary>
public sealed class Report(string title)
{
    private readonly StringBuilder _sb = new StringBuilder().AppendLine($"### {title}").AppendLine();

    public Report Line(string text) { _sb.AppendLine(Redact(text)); return this; }

    public Report Table(IEnumerable<string> headers, IEnumerable<IEnumerable<object?>> rows)
    {
        var h = headers.ToList();
        _sb.AppendLine("| " + string.Join(" | ", h) + " |");
        _sb.AppendLine("|" + string.Concat(Enumerable.Repeat("---|", h.Count)));
        foreach (var r in rows) _sb.AppendLine("| " + string.Join(" | ", r.Select(c => Redact(Cell(c)))) + " |");
        _sb.AppendLine();
        return this;
    }

    /// <summary>Prints to console and appends to <paramref name="path"/>.</summary>
    public void Write(string path)
    {
        string text = _sb.ToString();
        Console.WriteLine(text);
        File.AppendAllText(path, text + Environment.NewLine);
    }

    private static string Cell(object? c) => c switch
    {
        null => "–",
        double d => d.ToString("0.###"),
        TimeSpan t => $"{t.TotalMilliseconds:0} ms",
        _ => c.ToString()!.Replace("|", "\\|").Replace("\r", "").Replace("\n", " "),
    };

    private static readonly Regex[] s_patterns =
    [
        new(@"(?i)(api[-_]?key|authorization|bearer|password|secret|token)\s*[:=]\s*\S+"),
        new(@"(?i)\bsk-[A-Za-z0-9_\-]{8,}"),
        new(@"(?i)([?&]sig=)[^&\s]+"),
        new(@"(?i)https?://[a-z0-9\-]+\.(openai\.azure\.com|cognitiveservices\.azure\.com|search\.windows\.net|services\.ai\.azure\.com)\S*"),
        new(@"(?i)\b[a-z0-9\-]+\.(openai\.azure\.com|cognitiveservices\.azure\.com|search\.windows\.net|services\.ai\.azure\.com|postgres\.database\.azure\.com)\b"),
        new(@"(?i)[A-Z]:\\Users\\[^\\\s]+"),
        new(@"(?i)/(home|Users)/[^/\s]+"),
    ];

    public static string Redact(string s)
    {
        foreach (var p in s_patterns) s = p.Replace(s, "[redacted]");
        return s;
    }
}
