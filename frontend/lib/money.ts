export type ParsedAmount = { minor: number; error?: undefined } | { minor?: undefined; error: string };

/** Converts euros typed by the user to cents. Works on the text, because 1.15 * 100 is not 115 in floating point. */
export function parseEuros(input: string): ParsedAmount {
  const text = input.trim();
  if (text === "") return { error: "Enter an amount." };
  if (text.includes(",")) return { error: "Do not use commas. Write one thousand euros as 1000 or 1000.00." };

  const match = /^(\d+)(?:\.(\d{1,2}))?$/.exec(text);
  if (!match) return { error: "Enter euros as a number with at most two decimals, such as 200 or 200.50." };

  const minor = Number(match[1] + (match[2] ?? "").padEnd(2, "0"));
  if (minor === 0) return { error: "Enter an amount above zero." };
  if (!Number.isSafeInteger(minor)) return { error: "This amount is too large." };
  return { minor };
}

const euros = new Intl.NumberFormat("en-IE", { style: "currency", currency: "EUR" });

export function formatEuros(minor: number): string {
  return euros.format(minor / 100);
}
