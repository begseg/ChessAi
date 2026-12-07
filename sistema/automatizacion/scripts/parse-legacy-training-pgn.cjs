/*
 * Parses legacy PGN files for the local training-catalog importer.
 * It deliberately has no database access and never writes legacy files.
 */
const fs = require("node:fs");
const { Chess } = require("../../codigo/aplicaciones/apps/chess-web/node_modules/chess.js");

const [inputPath, outputPath] = process.argv.slice(2);
if (!inputPath || !outputPath) throw new Error("Usage: node parse-legacy-training-pgn.cjs <input> <output>");

const standardFen = "rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1";
const sources = JSON.parse(fs.readFileSync(inputPath, "utf8"));
const parsed = [];
const rejected = [];

for (const source of sources) {
  try {
    if (!fs.existsSync(source.path)) throw new Error("PGN file is missing");
    const pgn = fs.readFileSync(source.path, "utf8").replace(/^\uFEFF/, "").trim();
    if (!pgn) throw new Error("PGN file is empty");
    if (pgn.length > 20000) throw new Error("PGN exceeds the target maximum length");

    const chess = new Chess();
    chess.loadPgn(pgn);
    const history = chess.history({ verbose: true });
    if (!history.length) throw new Error("PGN contains no moves");

    const headers = chess.getHeaders();
    const first = history[0];
    const last = history.at(-1);
    const uci = history.map((move) => `${move.from}${move.to}${move.promotion ?? ""}`);
    parsed.push({
      ...source,
      pgn,
      fen: headers.FEN || standardFen,
      firstSan: first.san,
      lastSan: last.san,
      solutionMoves: uci.join(" "),
    });
  } catch (error) {
    rejected.push({ id: source.id, reason: error instanceof Error ? error.message : "Unknown PGN parser error" });
  }
}

fs.writeFileSync(outputPath, JSON.stringify({ parsed, rejected }), "utf8");
