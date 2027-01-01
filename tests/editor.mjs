import assert from "node:assert/strict";
import { preview } from "../src/wwwroot/App_Plugins/ChessDiagrams/position.js";

const end = "7k/8/5KQ1/8/8/8/8/8";
const initial = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR";
const sample = preview(end + " b - - 0 1");
assert.equal(sample.cells.get("g6"), "♕");
assert.equal(sample.cells.get("h8"), "♚");
assert.equal(sample.cells.size, 3);
assert.equal(
  sample.description,
  "Black to move. White has a king on f6, a queen on g6. Black has a king on h8.",
);
assert.equal(preview(initial + " w KQkq - 0 1").cells.size, 32);
assert(preview(end).description.startsWith("Side to move unspecified."));
for (const invalid of [
  "",
  null,
  undefined,
  1234,
  "1".repeat(300),
  "8/8",
  "<img>",
  "8/8/8/8/8/8/8/8",
  "7k/6K1/8/8/8/8/8/8",
  "7k/8/5KQ1/8/8/8/8/44",
  "7k/8/5KQ1/8/8/8/8/p7",
  end + " x",
  end + " b K",
  end + " b KK - 0 1",
  end + " w - b3 0 1",
  end + " b - - -1 1",
  end + " b - - 0 0",
  end + " b - - 0 2147483648",
]) {
  const r = preview(invalid);
  assert(r.error);
  assert.equal(r.cells, undefined);
}
// All two-king boards, including all 420 directed adjacent placements.
let accepted = 0;
for (let a = 0; a < 64; a++)
  for (let b = 0; b < 64; b++) {
    if (a === b) continue;
    const cells = Array(64).fill(".");
    cells[a] = "K";
    cells[b] = "k";
    const fen = cells
      .join("")
      .match(/.{8}/g)
      .map((s) => s.replace(/\.+/g, (x) => String(x.length)))
      .join("/");
    const valid =
      Math.abs((a >> 3) - (b >> 3)) > 1 || Math.abs((a % 8) - (b % 8)) > 1;
    const view = preview(fen);
    assert.equal(!view.error, valid, fen);
    if (valid) accepted++;
  }
assert.equal(accepted, 3612);
console.log(
  "Checked 4,032 two-king placements plus common formatting and material errors.",
);
