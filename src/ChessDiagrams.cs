using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.PublishedContent;

namespace Poyesh.ChessDiagrams;

/// <summary>Registers a stateless renderer during normal Umbraco composition.</summary>
public sealed class ChessDiagramComposer : IComposer
{
    /// <inheritdoc />
    public void Compose(IUmbracoBuilder builder) => builder.Services.TryAddSingleton<ChessDiagrams>();
}

/// <summary>Renders plain text descriptions or HTML suitable for use in Razor.</summary>
public sealed class ChessDiagrams
{
    private const string Symbols = "KQRBNPkqrbnp";
    private static readonly string[] Names = ["king", "queen", "rook", "bishop", "knight", "pawn"];

    /// <summary>Read a text field from a content node or block. Missing, invalid and non-text values produce no HTML.</summary>
    public IHtmlContent FromContent(IPublishedElement? element, string propertyAlias, string? caption = null,
        bool blackAtBottom = false, string? culture = null, string? segment = null)
    {
        if (element is null || string.IsNullOrWhiteSpace(propertyAlias))
            return HtmlString.Empty;
        var raw = element.GetProperty(propertyAlias)?.GetValue(culture, segment);
        return Render(raw as string, caption, blackAtBottom);
    }

    /// <summary>Describe a position with coordinates in a stable order regardless of the visual orientation.</summary>
    public string Describe(ChessPosition position)
    {
        ArgumentNullException.ThrowIfNull(position);
        var text = new StringBuilder(position.SideToMove is null ? "Side to move unspecified." : position.SideToMove + " to move.");
        var byPiece = new List<string>?[Symbols.Length];
        foreach (var file in "abcdefgh")
            foreach (var rank in "12345678")
            {
                string square = $"{file}{rank}";
                if (position.At(square) is char piece)
                {
                    int i = Symbols.IndexOf(piece);
                    (byPiece[i] ??= []).Add(Names[i % 6] + " on " + square);
                }
            }
        for (int start = 0; start <= 6; start += 6)
        {
            var pieces = new List<string>();
            for (int i = start; i < start + 6; i++)
                if (byPiece[i] is { } entries)
                    pieces.AddRange(entries);
            text.Append(start == 0 ? " White has a " : " Black has a ").AppendJoin(", a ", pieces).Append('.');
        }
        return text.ToString();
    }

    /// <summary>Render a static figure. The visible caption is plain text. Invalid notation never appears in the output.</summary>
    public IHtmlContent Render(string? notation, string? caption = null, bool blackAtBottom = false)
    {
        if (!ChessPosition.TryParse(notation, out var board, out _) || board is null)
            return HtmlString.Empty;
        string files = blackAtBottom ? "hgfedcba" : "abcdefgh";
        string ranks = blackAtBottom ? "12345678" : "87654321";
        string title = string.IsNullOrWhiteSpace(caption) ? "Chess position" : caption.Trim();
        var html = new StringBuilder("<figure class=\"chess-diagram\"><figcaption dir=\"auto\">");
        html.Append(HtmlEncoder.Default.Encode(title)).Append("</figcaption><div lang=\"en\" dir=\"ltr\"><p>")
            .Append(Describe(board)).Append("</p><table><caption>")
            .Append(blackAtBottom ? "Black" : "White").Append(" at the bottom</caption>")
            .Append("<thead><tr><td></td>");
        foreach (char file in files)
            html.Append("<th scope=\"col\">").Append(file).Append("</th>");
        html.Append("</tr></thead><tbody>");
        foreach (char rank in ranks)
        {
            html.Append("<tr><th scope=\"row\">").Append(rank).Append("</th>");
            foreach (char file in files)
            {
                string point = $"{file}{rank}";
                char? symbol = board.At(point);
                string tone = (file - 'a' + rank - '1') % 2 == 0 ? "dark" : "light";
                html.Append("<td class=\"").Append(tone).Append("\" data-square=\"").Append(point).Append("\">");
                if (symbol is char piece)
                {
                    int i = Symbols.IndexOf(piece);
                    string label = (i < 6 ? "White " : "Black ") + Names[i % 6];
                    html.Append("<span role=\"img\" aria-label=\"").Append(label)
                        .Append("\">").Append((char)(0x2654 + i)).Append("</span>");
                }
                html.Append("</td>");
            }
            html.Append("</tr>");
        }
        return new HtmlString(html.Append("</tbody></table></div></figure>").ToString());
    }
}
