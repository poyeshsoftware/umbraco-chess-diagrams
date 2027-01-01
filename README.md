# Chess Diagrams for Umbraco 17

A chess worksheet should make sense when the diagram is missing. This package lets an editor paste a position, check it from either side and give it a question of their own. The published page has a coordinate table, a visible piece list and a side-to-move announcement. Readers can use the description alone. The visitor needs no JavaScript, downloaded chess font or analysis service.

## Try a one-square change

Paste this into the **Chess position** field.

```text
7k/8/5KQ1/8/8/8/8/8 b - - 0 1
```

Ask which square Black can use. The text should say “Black to move. White has a king on f6, a queen on g6. Black has a king on h8.” Black has no move, and h8 is safe. That makes the position stalemate. Now move the queen one rank up.

```text
7k/6Q1/5K2/8/8/8/8/8 b - - 0 1
```

The queen attacks h8 from g7. The white king protects the queen, so Black cannot capture it. This time it is checkmate. A teacher can use the [Chess Moment lesson on checkmate and stalemate](https://boardgammon.com/chess/learn/check-mate-stalemate/) for the distinction, then have the class explain the difference using only the two descriptions.

The positions are deliberately small. The software describes the board. It never labels a position as check, mate or stalemate, recommends moves or uploads the notation.

## Install

Use a .NET 10 web project on Umbraco 17.9.x. The package references Umbraco.Cms.Core from 17.9.0 inclusive to 18.0.0 exclusive. Use a current patched runtime and review the dependency report for your site.

```sh
dotnet add package Poyesh.Umbraco.ChessDiagrams --version 1.0.0
dotnet build
```

Restart the site. Leave normal composer discovery enabled. The package registers a stateless renderer and a backoffice property editor. The backoffice files are served from `/App_Plugins/ChessDiagrams/`. The property editor uses the built-in `Umbraco.Plain.String` schema. No database migration or API token is needed.

1. In Settings create a data type and search for **Chess position** under Board games.
2. On a document type or an element type, create a field with alias `chessFen` using this data type. Add a plain text field `chessCaption` for the author’s question or explanation and a true/false field `blackAtBottom` if you want to set the published orientation.
3. In Content, paste a position. Check the piece list and the active side. The preview switch flips the editor board only. The separate true/false field sets the published orientation. Only the original notation string is saved to `chessFen`.
4. Copy [the Razor partial](https://github.com/poyeshsoftware/umbraco-chess-diagrams/blob/main/samples/ChessDiagram.cshtml) to `Views/Partials/ChessDiagram.cshtml`. Copy [the optional print styles](https://github.com/poyeshsoftware/umbraco-chess-diagrams/blob/main/samples/chess-diagram.css) into your site stylesheet. Both examples are also included under `examples/` inside the NuGet archive.
5. Call the partial from a page view with `@await Html.PartialAsync("ChessDiagram", Model)`. In a block partial pass the published element, usually `Model.Content`. The partial uses the three aliases above. Replace them if your schema differs.

## Render an existing text property

You do not have to change an existing content model to use the renderer. The following example accepts a published element with a text field called `position`. Replace the caption and alias as needed.

```cshtml
@inject Poyesh.ChessDiagrams.ChessDiagrams Diagrams
@Diagrams.FromContent(Model, "position", "Can the king take the queen?", blackAtBottom: true)
```

For a variant field, supply the culture and segment by name. The adapter passes them directly to the published property and does not search ancestors. For example, `Diagrams.FromContent(Model, "chessFen", culture: "de-DE")` reads the German variant. The generated piece names are English, with a language attribute. The author’s caption inherits the page language and detects its own writing direction.

If your view already has the string, use `@Diagrams.Render(fen, caption, blackAtBottom: false)`. The HTML encoder treats the caption as text. Do not wrap input in Html.Raw. The board and labels are generated from a fixed alphabet. Piece ordering in the text stays the same when the view flips.

## Input and failure behavior

| Input | Handling |
|---|---|
| Piece placement alone | Eight ranks from rank 8 to rank 1. The side to move remains unspecified. |
| Placement followed by w or b | Announces the side to move. |
| Standard six-field FEN | Checks the side, castling symbols in KQkq order, en passant square syntax and signed 32-bit counter bounds. The halfmove clock must be nonnegative and the fullmove number positive. |
| Missing property, bad notation or a non-text value | No public figure. The editor can still show the raw input for correction. |

Each rank must account for eight squares. Use a single digit for each run of empty squares. The parser rejects consecutive digits, unknown symbols, adjacent kings, missing or extra kings, pawns on the back ranks, more than eight pawns per side and more than sixteen pieces per side. Input is limited to 256 characters. Use ordinary spaces between fields.

The preview gives advice. It does not prevent an Umbraco editor from saving a draft containing a mistake. Treat the server parser as authoritative when importing material. Neither check proves that a game history exists, verifies castling rights against the board, tests whether an en passant capture is legal or validates Chess960.

```csharp
using Poyesh.ChessDiagrams;

var renderer = new ChessDiagrams();
if (ChessPosition.TryParse("7k/8/5KQ1/8/8/8/8/8 b", out var board, out var error)
    && board is not null)
{
    Console.WriteLine(renderer.Describe(board));
    Console.WriteLine(board.At("g6")); // Q
}
else
{
    Console.WriteLine(error);
}
```

## Accessibility and print checks

The description appears before the table. Row and column headers preserve coordinates, occupied cells name the colour and piece, and the diagram does not rely on a color difference to explain play. The file order is preserved on right-to-left pages. Each square has a `data-square` attribute. A missing chess glyph leaves the text alternative intact. In a printed copy the sample stylesheet outlines every square so disabling background printing still leaves a grid.

On your theme, hide the board and try to reconstruct it from the description. Restore it, flip the orientation and confirm that a1 stays dark and the king stays on h8. Check keyboard navigation, zoom and print preview. Captions are useful for information that a piece list cannot express, such as what the reader should compare. This package does not certify accessibility for a whole site.

## Removal and maintenance

Before removing the package, back up your content, migrate the field to a compatible plain text editor in a test copy and compare the raw notation on each variant. Remove the partial, all `@inject` references and the optional styles. Then run `dotnet remove package Poyesh.Umbraco.ChessDiagrams` and rebuild. Switch the data type before removal so editors do not lose their editing UI. The package does not delete content or create tables.

To work on the source, run these checks from the repository root with .NET 10 and Node 22.14 or newer.

```sh
dotnet run -c Release --project tests
node tests/editor.mjs
dotnet pack src -c Release -o out
```

For a reproducible report, include the CMS and runtime versions, a minimal position, expected output and which orientation you used. Leave unpublished site content and credentials out of [issue reports](https://github.com/poyeshsoftware/umbraco-chess-diagrams/issues).

MIT licensed. Poyesh Software developed this independent package with AI assistance. It has no affiliation with Umbraco HQ.
