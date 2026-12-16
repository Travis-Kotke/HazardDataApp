using System.Net;
using Markdig;

namespace HazardDataApp.UI.Views;

// Markdown stays in articles.body. HTML is generated only for the local preview.
internal static class ArticleMarkdown
{
    private static readonly MarkdownPipeline pipeline = new MarkdownPipelineBuilder()
        .DisableHtml().UseSoftlineBreakAsHardlineBreak().Build();

    public static string Preview(string? title, string? body)
    {
        var content = Markdown.ToHtml(body ?? "", pipeline);
        var heading = WebUtility.HtmlEncode(title ?? "");
        return $$"""
            <!doctype html>
            <html><head><meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <meta http-equiv="Content-Security-Policy" content="default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'">
            <style>
            body { margin: 20px; background: white; color: #26364A; font: 16px/1.6 system-ui, sans-serif; overflow-wrap: anywhere; }
            h1,h2,h3,h4,h5,h6 { color: #172B4D; line-height: 1.3; }
            h1 { font-size: 26px; } h2 { font-size: 22px; }
            a { color: #087E8B; } pre { white-space: pre-wrap; background: #F3F7FB; padding: 12px; }
            blockquote { border-left: 3px solid #087E8B; margin-left: 0; padding-left: 16px; }
            </style></head><body><h1>{{heading}}</h1>{{content}}</body></html>
            """;
    }

    public static (string Text, int Cursor, int Selection) Format(string text, int cursor, int selection, string format)
    {
        cursor = Math.Clamp(cursor, 0, text.Length);
        selection = Math.Clamp(selection, 0, text.Length - cursor);
        if (format is "heading" or "bullets" or "numbered")
        {
            var start = cursor == 0 ? 0 : text.LastIndexOf('\n', cursor - 1) + 1;
            var end = cursor + selection;
            if (selection > 0 && text[end - 1] == '\n') end--;
            var nextLine = text.IndexOf('\n', end);
            end = nextLine < 0 ? text.Length : nextLine;
            var lines = text[start..end].Split('\n');
            var replacement = string.Join("\n", lines.Select((line, index) =>
                (format == "heading" ? "## " : format == "bullets" ? "- " : $"{index + 1}. ") + line));
            return (text[..start] + replacement + text[end..], start, replacement.Length);
        }

        var selectedText = selection > 0 ? text.Substring(cursor, selection)
            : format == "bold" ? "bold text" : format == "italic" ? "italic text" : "link text";
        if (format == "link")
        {
            const string url = "https://example.com";
            var replacement = $"[{selectedText}]({url})";
            return (text[..cursor] + replacement + text[(cursor + selection)..], cursor + selectedText.Length + 3, url.Length);
        }
        var marker = format == "bold" ? "**" : "*";
        return (text[..cursor] + marker + selectedText + marker + text[(cursor + selection)..],
            cursor + marker.Length, selectedText.Length);
    }
}
