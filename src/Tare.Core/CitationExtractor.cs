using System.Text.RegularExpressions;

namespace Tare.Core;

/// <summary>
/// Collects the URLs a document cites, with their spans. <see cref="GroundingSignal"/> only
/// asks whether a link is near a claim; this pulls the link out so a later layer can ask the
/// harder question - whether the thing on the other end is there at all.
/// <para>
/// Deliberately shape-blind: a markdown link target, an angle-bracket autolink and a bare
/// URL are all just a URL once extracted, and every one of them is a reader's route to the
/// source. Fenced code is skipped, because a URL in a shell snippet is an instruction rather
/// than a citation. Known limits, both cheap to live with: a URL containing brackets or
/// parentheses is clipped at the first one, and inline code spans are not treated as code.
/// </para>
/// <para>
/// Every occurrence is returned, including repeats of the same URL - the span is the point,
/// and a caller that wants one request per URL can group by <see cref="Citation.Url"/>.
/// </para>
/// </summary>
public static partial class CitationExtractor
{
    /// <summary>Characters a sentence tends to leave stuck to the end of a bare URL.</summary>
    private const string TrailingPunctuation = ".,;:!?'\"";

    public static IReadOnlyList<Citation> Extract(string source)
    {
        var citations = new List<Citation>();
        foreach (var block in MarkdownBlocker.Parse(source))
        {
            if (block.Kind == BlockKind.CodeFence)
            {
                continue;
            }

            foreach (Match match in UrlRule().Matches(block.Text))
            {
                var url = match.Value.TrimEnd(TrailingPunctuation.ToCharArray());
                var start = block.StartChar + match.Index;
                citations.Add(new Citation(url, block.Index, start, start + url.Length));
            }
        }

        return citations;
    }

    /// <summary>
    /// Resolves footnote markers to the URLs their definitions name. Two shapes are read: a
    /// footnote reference <c>[^id]</c> with a <c>[^id]:</c> definition, and a numbered reference
    /// <c>[n]</c> with a <c>[n]:</c> or <c>[n] </c> entry at the start of a line. A definition
    /// resolves to the first URL on its line; when one label is defined twice the first
    /// definition wins, as it does for markdown link references.
    /// <para>
    /// A marker with no definition, or a definition with no URL, resolves to nothing, and
    /// fenced code is skipped in both directions. HTML <c>&lt;sup&gt;</c> markers are not read.
    /// </para>
    /// </summary>
    public static FootnoteReferences ExtractFootnotes(string source)
    {
        var blocks = MarkdownBlocker.Parse(source).Where(b => b.Kind != BlockKind.CodeFence).ToList();
        var targets = new Dictionary<string, string>(StringComparer.Ordinal);
        var definitions = new List<(int StartChar, int EndChar)>();

        foreach (var block in blocks)
        {
            var lineStart = 0;
            while (lineStart <= block.Text.Length)
            {
                var newline = block.Text.IndexOf('\n', lineStart);
                var lineEnd = newline < 0 ? block.Text.Length : newline;
                var line = block.Text[lineStart..lineEnd];

                if (DefinitionRule().Match(line) is { Success: true } definition)
                {
                    definitions.Add((block.StartChar + lineStart, block.StartChar + lineEnd));
                    var url = UrlRule().Match(line, definition.Length);
                    if (url.Success)
                    {
                        targets.TryAdd(definition.Groups["label"].Value,
                            url.Value.TrimEnd(TrailingPunctuation.ToCharArray()));
                    }
                }

                if (newline < 0)
                {
                    break;
                }

                lineStart = newline + 1;
            }
        }

        var markers = new List<Citation>();
        if (targets.Count == 0)
        {
            return new FootnoteReferences(markers, definitions);
        }

        foreach (var block in blocks)
        {
            foreach (Match match in MarkerRule().Matches(block.Text))
            {
                var start = block.StartChar + match.Index;
                var end = start + match.Length;
                if (definitions.Any(d => start >= d.StartChar && end <= d.EndChar)
                    || !targets.TryGetValue(match.Groups["label"].Value, out var url))
                {
                    continue;
                }

                markers.Add(new Citation(url, block.Index, start, end));
            }
        }

        return new FootnoteReferences(markers, definitions);
    }

    // The label keeps its caret, so [^1] and [1] stay separate namespaces as they are in markdown.
    [GeneratedRegex(@"^[ \t]{0,3}\[(?<label>\^[^\]\s]+|\d+)\](?::|[ \t])")]
    private static partial Regex DefinitionRule();

    // A marker followed by "(" is the text of an inline link, whose URL is already in the prose.
    [GeneratedRegex(@"\[(?<label>\^[^\]\s]+|\d+)\](?![(:])")]
    private static partial Regex MarkerRule();

    // http(s) only: those are the schemes a checker can resolve. The excluded characters are
    // the markdown delimiters a URL is usually wrapped in, so the match stops at the closing
    // paren of a link target or the closing angle bracket of an autolink.
    [GeneratedRegex(@"https?://[^\s<>()\[\]""']+", RegexOptions.IgnoreCase)]
    private static partial Regex UrlRule();
}
