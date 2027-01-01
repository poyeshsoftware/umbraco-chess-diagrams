import { UmbChangeEvent } from "@umbraco-cms/backoffice/event";
import { preview } from "./position.js";

const tag = "poyesh-chess-diagram-editor";
export class ChessEditor extends HTMLElement {
  #raw;
  #input;
  #summary;
  #board;
  #flipped = false;
  constructor() {
    super();
    const root = this.attachShadow({ mode: "open" });
    root.innerHTML = `
      <style>
        :host{display:block;color:inherit}
        label{display:grid;gap:.45rem;font-weight:600}
        input,button{box-sizing:border-box;font:inherit;color:inherit;background:transparent;border:1px solid currentColor;padding:.55rem;border-radius:4px}
        input{width:100%;font:16px monospace}
        button{cursor:pointer;margin:.35rem 0}
        .grid{display:grid;grid-template-columns:repeat(9,minmax(0,1fr));max-width:23rem;container-type:inline-size}
        .grid[hidden]{display:none}
        .grid span{aspect-ratio:1;display:grid;place-items:center}
        .square{color:#102d31;font:clamp(16px,8cqw,31px)/1 serif;background:#f8f6ea}
        .dark{background:#a6c5bb}
        small{display:block;margin:.5rem 0}
        [data-error]{font-weight:bold}
        button:focus-visible,input:focus-visible{outline:3px solid currentColor;outline-offset:3px}
      </style>
      <section lang="en" dir="ltr">
        <label>Position (FEN)<input type="text" spellcheck="false" autocomplete="off" aria-describedby="hint message"></label>
        <small id="hint">Use the placement alone, add w or b, or paste a full FEN. Only the notation is saved. The preview checks structure, not legality.</small>
        <p id="message" role="status"></p>
        <button type="button" aria-pressed="false">Preview with Black at the bottom</button>
        <div class="grid" aria-hidden="true" hidden></div>
      </section>`;
    this.#board = root.querySelector(".grid");
    this.#summary = root.querySelector("#message");
    this.#input = root.querySelector("input");
    this.#input.addEventListener("input", () => {
      if (this.readonly) return;
      this.#raw = this.#input.value;
      this.#paint();
      this.dispatchEvent(new UmbChangeEvent());
    });
    const flip = root.querySelector("button");
    flip.addEventListener("click", () => {
      this.#flipped = !this.#flipped;
      flip.setAttribute("aria-pressed", String(this.#flipped));
      this.#paint();
    });
    this.#paint();
  }
  get readonly() {
    return this.#input.readOnly;
  }
  set readonly(value) {
    this.#input.readOnly = Boolean(value);
  }
  get value() {
    return this.#raw;
  }
  set value(newValue) {
    this.#raw = typeof newValue === "string" ? newValue : undefined;
    this.#input.value = this.#raw ?? "";
    this.#paint();
  }
  #paint() {
    const view = preview(this.#raw);
    this.#board.replaceChildren();
    this.#board.hidden = !!view.error;
    this.#input.setAttribute(
      "aria-invalid",
      String(!!(this.#raw && view.error)),
    );
    this.#summary.toggleAttribute("data-error", !!(this.#raw && view.error));
    this.#summary.textContent = !this.#raw
      ? "No position entered."
      : (view.error ?? view.description);
    if (view.error) return;
    const files = this.#flipped ? "hgfedcba" : "abcdefgh";
    const ranks = this.#flipped ? "12345678" : "87654321";
    const add = (text, cls = "") => {
      const cell = document.createElement("span");
      cell.className = cls;
      cell.textContent = text;
      this.#board.append(cell);
    };
    add("");
    for (const f of files) add(f);
    for (const rank of ranks) {
      add(rank);
      for (const f of files) {
        const dark = (f.charCodeAt(0) - 97 + Number(rank) - 1) % 2 === 0;
        add(view.cells.get(f + rank) ?? "", dark ? "square dark" : "square");
      }
    }
  }
}
if (!customElements.get(tag)) customElements.define(tag, ChessEditor);
export { ChessEditor as element };
