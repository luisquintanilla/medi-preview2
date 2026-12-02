// Generates the S6 PDF corpus from corpus/docs/*.md (CC0, written for this repo):
//   corpus/pdf/handbook.pdf          native-text PDF, each source doc starts a new A4 page, standard fonts
//   corpus/pdf/handbook-p{N}.png     the same pages rendered as images ("scans"), for vision providers
//   corpus/pdf/handbook-pages.json   ground truth: page number -> source doc and plain text
//   ./run.ps1 s6-hero/make-handbook.cs -Variant v7904
#:package PdfPig@0.1.15
#:package System.Drawing.Common@10.0.5
#:property TargetFramework=net10.0
#:property PublishAot=false
#:property NoWarn=$(NoWarn);CA1416

using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;

const double PageW = 595, PageH = 842, Margin = 72;
const int Scale = 2;
string here = Path.GetDirectoryName(Here())!;
string docs = Path.Combine(here, "..", "corpus", "docs");
string outDir = Path.Combine(here, "..", "corpus", "pdf");
Directory.CreateDirectory(outDir);

// Fixed order so page numbers are stable.
string[] order = ["fares.md", "schedule.md", "accessibility.md", "incidents.md", "lost-property.md", "api.md"];

var pages = new List<PageModel>();
foreach (string name in order)
{
    PageModel page = NewPage(name);
    double y = PageH - Margin;
    bool inCode = false;
    foreach (string raw in File.ReadAllLines(Path.Combine(docs, name)))
    {
        if (raw.StartsWith("```", StringComparison.Ordinal)) { inCode = !inCode; continue; }
        if (!inCode && Regex.IsMatch(raw, @"^\|[\s\-|:]+\|$")) continue;

        (string text, Style style, double indent) = inCode ? (raw, Style.Code, 12) : Convert(raw);
        if (text.Length == 0) { y -= 8; continue; }
        double size = style switch { Style.H1 => 18, Style.H2 => 14, Style.Code => 10, _ => 11 };
        int wrap = style == Style.Code ? 80 : 78 - (int)(indent / 6);
        foreach (string line in Wrap(text, wrap))
        {
            double lh = size * 1.7;
            if (y - lh < Margin + 20)
            {
                page = NewPage(name);
                y = PageH - Margin;
            }
            y -= lh;
            page.Lines.Add(new(line, style, size, Margin + indent, y));
        }
        if (style is Style.H1 or Style.H2) y -= 4;
    }
}

// PDF.
var builder = new PdfDocumentBuilder();
var fonts = new Dictionary<Style, PdfDocumentBuilder.AddedFont>
{
    [Style.H1] = builder.AddStandard14Font(Standard14Font.HelveticaBold),
    [Style.H2] = builder.AddStandard14Font(Standard14Font.HelveticaBold),
    [Style.Body] = builder.AddStandard14Font(Standard14Font.Helvetica),
    [Style.Code] = builder.AddStandard14Font(Standard14Font.Courier),
};
for (int i = 0; i < pages.Count; i++)
{
    var pb = builder.AddPage(PageSize.A4);
    foreach (var l in pages[i].Lines) pb.AddText(l.Text, l.Size, new PdfPoint(l.X, l.Y), fonts[l.Style]);
    pb.AddText($"Harbor Line handbook - page {i + 1}", 9, new PdfPoint(Margin, 40), fonts[Style.Body]);
}
File.WriteAllBytes(Path.Combine(outDir, "handbook.pdf"), builder.Build());

// Page images.
foreach (var old in Directory.GetFiles(outDir, "handbook-p*.png")) File.Delete(old);
for (int i = 0; i < pages.Count; i++)
{
    using var bmp = new Bitmap((int)(PageW * Scale), (int)(PageH * Scale));
    using (var g = Graphics.FromImage(bmp))
    {
        g.Clear(Color.White);
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
        foreach (var l in pages[i].Lines.Append(new($"Harbor Line handbook - page {i + 1}", Style.Body, 9, Margin, 40)))
        {
            using var font = new Font(l.Style == Style.Code ? "Courier New" : "Arial", (float)(l.Size * Scale),
                l.Style is Style.H1 or Style.H2 ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel);
            g.DrawString(l.Text, font, Brushes.Black, (float)(l.X * Scale), (float)((PageH - l.Y - l.Size) * Scale));
        }
    }
    bmp.Save(Path.Combine(outDir, $"handbook-p{i + 1}.png"), ImageFormat.Png);
}

// Ground truth.
var truth = pages.Select((p, i) => new { page = i + 1, doc = p.Doc, text = string.Join(" ", p.Lines.Select(l => l.Text)) });
File.WriteAllText(Path.Combine(outDir, "handbook-pages.json"), JsonSerializer.Serialize(truth, new JsonSerializerOptions { WriteIndented = true }));
Console.WriteLine($"handbook.pdf: {pages.Count} pages ({string.Join(", ", pages.Select((p, i) => $"p{i + 1}={p.Doc}"))})");

PageModel NewPage(string doc) { var p = new PageModel(doc, []); pages.Add(p); return p; }

static (string, Style, double) Convert(string raw)
{
    string s = raw.TrimEnd();
    int indent = s.Length - s.TrimStart().Length;
    s = s.Trim();
    Style style = Style.Body;
    if (s.StartsWith("## ", StringComparison.Ordinal)) { style = Style.H2; s = s[3..]; }
    else if (s.StartsWith("# ", StringComparison.Ordinal)) { style = Style.H1; s = s[2..]; }
    else if (s.StartsWith("> ", StringComparison.Ordinal)) { s = s[2..]; indent += 2; }
    s = Regex.Replace(s, @"!\[([^\]]*)\]\([^)]*\)", "(Figure: $1)");
    s = Regex.Replace(s, @"\[([^\]]*)\]\([^)]*\)", "$1");
    s = s.Replace("**", "").Replace("`", "");
    if (s.StartsWith('|')) s = string.Join("    ", s.Trim('|').Split('|').Select(c => c.Trim()));
    return (s, style, indent * 6);
}

static IEnumerable<string> Wrap(string text, int width)
{
    var line = new System.Text.StringBuilder();
    foreach (string word in text.Split(' '))
    {
        if (line.Length > 0 && line.Length + 1 + word.Length > width) { yield return line.ToString(); line.Clear(); }
        if (line.Length > 0) line.Append(' ');
        line.Append(word);
    }
    if (line.Length > 0) yield return line.ToString();
}

static string Here([CallerFilePath] string path = "") => path;

enum Style { H1, H2, Body, Code }
record Line(string Text, Style Style, double Size, double X, double Y);
record PageModel(string Doc, List<Line> Lines);
