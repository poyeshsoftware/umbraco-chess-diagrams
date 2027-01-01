// Mirrors the server's structural checks. The CMS stores the original string.
const alphabet = "KQRBNPkqrbnp";
const titles = ["king", "queen", "rook", "bishop", "knight", "pawn"];

export function preview(value) {
  if (typeof value !== "string" || !value.trim() || value.length > 256)
    return { error: "Enter a position of up to 256 characters." };
  const fields = value.trim().split(/ +/);
  if (![1, 2, 6].includes(fields.length))
    return {
      error:
        "Use the placement, optionally with the side to move, or six FEN fields.",
    };
  if (fields.length > 1 && !["w", "b"].includes(fields[1]))
    return { error: "The side to move must be w or b." };
  if (fields.length === 6) {
    if (!/^(?:-|K?Q?k?q?)$/.test(fields[2]))
      return { error: "Use - or castling flags in KQkq order." };
    if (
      fields[3] !== "-" &&
      (!/^[a-h][36]$/.test(fields[3]) ||
        fields[3][1] !== (fields[1] === "w" ? "6" : "3"))
    )
      return { error: "Check the en passant square." };
    if (
      !fields
        .slice(4)
        .every((n) => /^[0-9]+$/.test(n) && Number(n) <= 2147483647) ||
      Number(fields[5]) < 1
    )
      return { error: "Check the halfmove and fullmove counters." };
  }
  const rows = fields[0].split("/");
  if (rows.length !== 8)
    return { error: "Supply eight ranks, starting with rank 8." };
  const cells = new Map();
  const bySymbol = new Map(Array.from(alphabet, (s) => [s, []]));
  for (let i = 0; i < 8; i++) {
    const row = rows[i];
    if (!/^[KQRBNPkqrbnp1-8]+$/.test(row) || /[1-8][1-8]/.test(row))
      return {
        error:
          "Check symbols and runs of empty squares on rank " + (8 - i) + ".",
      };
    const full = row.replace(/[1-8]/g, (x) => ".".repeat(Number(x)));
    if (full.length !== 8)
      return { error: "Rank " + (8 - i) + " needs eight squares." };
    if ((i === 0 || i === 7) && /[Pp]/.test(row))
      return { error: "Move pawns off the first and eighth ranks." };
    for (let j = 0; j < 8; j++) {
      const s = full[j];
      if (s === ".") continue;
      const square = "abcdefgh"[j] + (8 - i);
      cells.set(square, String.fromCharCode(0x2654 + alphabet.indexOf(s)));
      bySymbol.get(s).push(square);
    }
  }
  const [k, K] = ["k", "K"].map((s) => bySymbol.get(s));
  if (k.length !== 1 || K.length !== 1)
    return { error: "Place exactly one king of each colour." };
  if (
    [0, 1].every((i) => Math.abs(k[0].charCodeAt(i) - K[0].charCodeAt(i)) <= 1)
  )
    return { error: "Kings cannot be adjacent." };
  const text = [
    fields.length === 1
      ? "Side to move unspecified."
      : fields[1] === "w"
        ? "White to move."
        : "Black to move.",
  ];
  for (const team of ["KQRBNP", "kqrbnp"]) {
    const labels = Array.from(team).flatMap((s, i) =>
      bySymbol
        .get(s)
        .sort()
        .map((p) => titles[i] + " on " + p),
    );
    if (labels.length > 16 || bySymbol.get(team[5]).length > 8)
      return { error: "A side can have at most 16 pieces and 8 pawns." };
    text.push(
      (team[0] === "K" ? "White" : "Black") +
        " has a " +
        labels.join(", a ") +
        ".",
    );
  }
  return { cells, description: text.join(" ") };
}
