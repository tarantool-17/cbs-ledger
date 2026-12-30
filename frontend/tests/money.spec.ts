import { expect, test } from "@playwright/test";
import { formatEuros, parseEuros } from "../lib/money";

test("accepts euros with up to two decimals", () => {
  const cases: [string, number][] = [
    ["200", 20000], ["200.5", 20050], ["200.50", 20050], ["0.29", 29], ["1.15", 115], ["0.01", 1],
    ["1000.00", 100000], [" 5 ", 500], ["007", 700], ["90071992547409.91", 9007199254740991],
  ];
  for (const [text, minor] of cases) expect(parseEuros(text), text).toEqual({ minor });
});

test("refuses everything else with an explanation", () => {
  const cases = ["", " ", "0", "0.00", "-5", "+5", "1,000", "1,5", "1.234", "2e4", "€5", "5 €", ".5", "5.", "1 000", "abc", "NaN", "0x10", "٣", "90071992547409.92", "9".repeat(400)];
  for (const text of cases) {
    const { minor, error } = parseEuros(text);
    expect(minor, text).toBeUndefined();
    expect(error, text).toBeTruthy();
  }
});

test("converts every amount from €0.01 to €1,000.00 exactly, in both directions", () => {
  for (let minor = 1; minor <= 100_000; minor++) {
    const text = `${Math.floor(minor / 100)}.${String(minor % 100).padStart(2, "0")}`;
    if (parseEuros(text).minor !== minor) throw new Error(`${text} became ${parseEuros(text).minor}`);
    if (formatEuros(minor).replace(/[€,]/g, "") !== text) throw new Error(`${minor} is shown as ${formatEuros(minor)}`);
  }
  expect(formatEuros(100_000)).toBe("€1,000.00");
  expect(formatEuros(0)).toBe("€0.00");
});
