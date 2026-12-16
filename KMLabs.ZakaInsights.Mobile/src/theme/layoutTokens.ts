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
  caption: { fontSize: 12, fontWeight: '400' },
  captionPill: { fontSize: 12, fontWeight: '600' },
  interactiveText: { textDecorationLine: 'underline' },
  compactLabel: { fontSize: 12, fontWeight: '700' },
  body: { fontSize: 14, fontWeight: '400', lineHeight: 19 },
  bodyLarge: { fontSize: 15, fontWeight: '400', lineHeight: 22 },
  input: { fontSize: 15, fontWeight: '400' },
  confirmation: { fontSize: 15, fontWeight: '400', lineHeight: 23 },
  button: { fontSize: 15, fontWeight: '800' },
  segment: { fontSize: 15, fontWeight: '700' },
  segmentSelected: { fontSize: 15, fontWeight: '800' },
  tab: { fontSize: 17, fontWeight: '700' },
  tabSelected: { fontSize: 17, fontWeight: '800' },
  compactTab: { fontSize: 15, fontWeight: '700' },
  compactTabSelected: { fontSize: 15, fontWeight: '800' },
  contentHeading: { fontSize: 17, fontWeight: '800' },
  sectionTitle: { fontSize: 22, fontWeight: '800' },
  subtitle: { fontSize: 24, fontWeight: '700' },
  sheetTitle: { fontSize: 28, fontWeight: '800', letterSpacing: -0.4 },
  screenTitle: { fontSize: 30, fontWeight: '800', letterSpacing: -0.6 },
  display: { fontSize: 34, fontWeight: '800' },
} as const;
