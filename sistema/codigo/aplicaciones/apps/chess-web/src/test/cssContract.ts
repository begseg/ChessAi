import { expect } from "vitest";

function normalizeCss(value: string) {
  return value
    .replace(/\s+/g, " ")
    .replace(/\s*([{}:;,>])\s*/g, "$1")
    .replace(/\(\s+/g, "(")
    .replace(/\s+\)/g, ")")
    .replace(/"/g, "'")
    .replace(/0\.(\d+)/g, ".$1")
    .trim();
}

/** Compara un fragmento CSS sin depender del formato aplicado al archivo. */
export function expectCssFragment(styles: string, fragment: string) {
  expect(normalizeCss(styles)).toContain(normalizeCss(fragment));
}
