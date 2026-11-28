namespace Tare.Core;

/// <summary>
/// A source a draft points at: the URL plus the span it occupies. Character offsets are
/// 0-based into the original source with <see cref="EndChar"/> exclusive, matching
/// <see cref="Block"/> and <see cref="Sentence"/>, so a report can send a reader to the
/// exact link rather than to the paragraph around it.
/// </summary>
public sealed record Citation(string Url, int BlockIndex, int StartChar, int EndChar);

/// <summary>
/// The footnote layer of a document. <see cref="Markers"/> holds one <see cref="Citation"/>
/// per marker that resolved: the URL its definition names, with the span of the marker
/// itself, so a report lands on the sentence that made the claim rather than on the
/// reference list. <see cref="Definitions"/> holds the spans of the definition lines, which
/// are entries in a reference list and never prose asserting anything.
/// </summary>
public sealed record FootnoteReferences(
    IReadOnlyList<Citation> Markers, IReadOnlyList<(int StartChar, int EndChar)> Definitions)
{
    /// <summary>Whether the citation sits on a definition line rather than in prose.</summary>
    public bool InDefinition(Citation citation) =>
        Definitions.Any(d => citation.StartChar >= d.StartChar && citation.EndChar <= d.EndChar);
}

/// <summary>
/// What became of one <see cref="Citation"/> when a claim source was asked whether it
/// exists. <see cref="Reason"/> is the short human phrase reported next to the status; it
/// says what happened, never what the source contains.
/// </summary>
public sealed record CitationCheck(Citation Citation, CitationStatus Status, string Reason);
