export const spacing = {
  xs: 4,
  sm: 8,
  md: 12,
  lg: 16,
  screen: 20,
  xl: 24,
  xxl: 32,
} as const;

export const radius = {
  sm: 8,
  md: 12,
  lg: 16,
  xl: 20,
  round: 999,
} as const;

export const typography = {
  label: { fontSize: 12, fontWeight: '800' },
  body: { fontSize: 14, lineHeight: 20 },
  heading: { fontSize: 30, fontWeight: '900', letterSpacing: -0.8, lineHeight: 36 },
  caption: { fontSize: 13, lineHeight: 19 },
} as const;
