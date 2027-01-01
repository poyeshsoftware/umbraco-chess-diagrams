using System.Reflection;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Html;
using Microsoft.Extensions.DependencyInjection;
using Poyesh.ChessDiagrams;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Models.PublishedContent;

int checks = 0;
void Check(bool assertion, string name)
{
    if (!assertion) throw new Exception(name);
    checks++;
}
string AsText(IHtmlContent html)
{
    using var writer = new StringWriter();
    html.WriteTo(writer, HtmlEncoder.Default);
    return writer.ToString();
}
const string endgame = "7k/8/5KQ1/8/8/8/8/8";
const string opening = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR";
var services = new ServiceCollection();
var builder = Stub.Create<IUmbracoBuilder>((method, _) => method == "get_Services" ? services : throw new Exception(method));
var composer = new ChessDiagramComposer();
composer.Compose(builder);
composer.Compose(builder);
using var provider = services.BuildServiceProvider();
var renderer = provider.GetServices<ChessDiagrams>().Single();
foreach (string fen in new[] { opening + " w KQkq - 0 1", endgame, endgame + " b",
    "rnbqkbnr/pppppppp/8/8/4P3/8/PPPP1PPP/RNBQKBNR b KQkq e3 0 1", opening + " w Kq - 0 1" })
{
    Check(ChessPosition.TryParse(fen, out _, out var why) && why == "", "accepted syntax");
}
foreach (string? bad in new string?[] { null, " ", new string('8', 257), "8/8", "<br>", opening + " x",
    "7k/8/5KQ2/8/8/8/8/8", "7k/8/5KQ/8/8/8/8/8", "8/8/8/8/8/8/8/8",
    "7k/8/5KQ1/8/8/8/8/44", "7k/8/5KX1/8/8/8/8/8", "7k/8/5KQ1/8/8/8/8/P7",
    "7k/6K1/8/8/8/8/8/8", "7k/8/5KK1/8/8/8/8/8", "7k/8/5KQ1/8/8/8/8/80",
    "7k/8/5KQ1/8/8/8/8/8P", "7k/8/5KQ1/PPPPPPPP/P7/8/8/8",
    "7k/8/5KQ1/RRRRRRRR/RRRRRRRR/8/8/8", endgame + " b -", endgame + " b qk - 0 1",
    endgame + " b kk - 0 1", endgame + " b - e6 0 1", endgame + " b - z3 0 1",
    endgame + " b - - -1 1", endgame + " w - - 0 0", endgame + " b - - 1 55555555555555555",
    endgame + " w - - 0 1 bad" })
{
    Check(!ChessPosition.TryParse(bad, out var failed, out var why) && failed is null && why.Length > 0, "reject input " + bad);
    Check(AsText(renderer.Render(bad)) == "", "untrusted input must be omitted");
}
ChessPosition.TryParse(endgame + " b", out var board, out _);
Check(board!.At("g6") == 'Q' && board.At("f6") == 'K' && board.At("h8") == 'k' && board.At("a1") == null, "coordinates");
Check(renderer.Describe(board) == "Black to move. White has a king on f6, a queen on g6. Black has a king on h8.", "description");
foreach (string bad in new[] { "", "z9", "a", "A1", "a10", "a0" })
{
    try { board.At(bad); Check(false, "bad square"); } catch (ArgumentException) { checks++; }
}
var text = AsText(renderer.Render(endgame, "Which square? <script>alert(1)</script> & \"k\""));
Check(text.Contains("&lt;script&gt;") && text.Contains("&amp;") && !text.Contains("<script>"), "escape caption");
Check(text.Contains("<div lang=\"en\" dir=\"ltr\">"), "board cells retain direction in RTL pages");
Check(text.Contains("<figcaption dir=\"auto\">"), "caption follows its own writing direction");
Check(text.Contains("Side to move unspecified."), "unknown side");
Check(text.Contains("data-square=\"g6\"><span role=\"img\" aria-label=\"White queen\">♕</span>"), "queen");
Check(text.Contains("class=\"dark\" data-square=\"a1\""), "dark a1");
foreach (bool flip in new[] { false, true })
{
    text = AsText(renderer.Render(opening + " w", blackAtBottom: flip));
    Check(text.Split("data-square=").Length == 65 && text.Split("aria-label=").Length == 33, "cells");
    Check(text.Split("scope=\"col\"").Length == 9 && text.Split("scope=\"row\"").Length == 9, "headers");
    Check(text.Split("data-square=\"")[1].StartsWith(flip ? "h1" : "a8"), "orientation");
    foreach (char file in "abcdefgh")
        foreach (char rank in "12345678") Check(text.Split($"data-square=\"{file}{rank}\"").Length == 2, "each square once");
}
var property = Stub.Create<IPublishedProperty>((method, args) =>
    method == "GetValue" && (string?)args[0] == "de-DE" && (string?)args[1] == "club" ? endgame + " b" : null);
var element = Stub.Create<IPublishedElement>((method, args) =>
    method == "GetProperty" && (string?)args[0] == "fen" ? property : null);
Check(AsText(renderer.FromContent(element, "fen", "Final", true, "de-DE", "club")) == AsText(renderer.Render(endgame + " b", "Final", true)), "variant property");
Check(AsText(renderer.FromContent(element, "fen")) == "", "no culture fallback");
Check(AsText(renderer.FromContent(element, "missing")) == "", "missing alias");
Check(AsText(renderer.FromContent(null, "fen")) == "", "missing element");
Console.WriteLine($"Passed {checks} checks.");

public class Stub : DispatchProxy
{
    private Func<string, object?[], object?>? handler;
    public static T Create<T>(Func<string, object?[], object?> f) where T : class
    {
        var item = Create<T, Stub>();
        ((Stub)(object)item).handler = f;
        return item;
    }
    protected override object? Invoke(MethodInfo? method, object?[]? args) =>
        handler!(method!.Name, args ?? []);
}
