export function money(value: unknown) {
  const amount = typeof value === "number" ? value : Number(value ?? 0);
  const formatted = Math.abs(amount).toLocaleString("en-ZA", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  });
  return amount < 0 ? `(R${formatted})` : `R${formatted}`;
}

export function date(value: unknown, options?: Intl.DateTimeFormatOptions) {
  if (!value) {
    return "—";
  }
  const parsed = new Date(String(value));
  return Number.isNaN(parsed.valueOf())
    ? String(value)
    : new Intl.DateTimeFormat(
        "en-ZA",
        options ?? { year: "numeric", month: "short", day: "2-digit" },
      ).format(parsed);
}

export function titleCase(value: string) {
  return value
    .replace(/([a-z])([A-Z])/g, "$1 $2")
    .replace(/[-_]/g, " ")
    .replace(/\b\w/g, (character) => character.toUpperCase());
}
