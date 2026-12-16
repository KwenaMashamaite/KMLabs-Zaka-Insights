/** Reserve room for the longest whole word rather than the entire label. */
export function footerMinimumWidth(label: string, fontSize: number, fontScale: number, sidePadding: number, accessoryWidth = 0) {
  const longest = Math.max(0, ...label.trim().split(/\s+/u).map((word) => Array.from(word).reduce(
    (width, letter) => width + (/[MW@%]/u.test(letter) ? 0.95 : /[ilI.,'!:]/u.test(letter) ? 0.3 : 0.65), 0)));
  return Math.max(44, Math.ceil(longest * fontSize * fontScale) + 2 * sidePadding + accessoryWidth + 2);
}
