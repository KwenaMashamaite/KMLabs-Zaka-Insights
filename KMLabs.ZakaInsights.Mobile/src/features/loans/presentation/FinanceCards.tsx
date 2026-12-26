import type { ReactNode } from 'react';
import { Pressable, StyleSheet, Text, View } from 'react-native';
import Svg, { Circle } from 'react-native-svg';
import { AppArtwork, type AppArtworkName } from '../../../shared/components/AppArtwork';
import { ControlIcon } from '../../../shared/components/ControlIcon';
import { Panel } from '../../../shared/components/Panel';
import { useSessionInteraction } from '../../../shared/interaction/SessionActivity';
import { useAppTheme } from '../../../theme/AppThemeProvider';
import { spacing, typography } from '../../../theme/layoutTokens';

export function FinanceSection({ title, detail }: { title: string; detail?: string }) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <Text accessibilityRole="header" style={[typography.contentHeading, styles.grow, { color: colors.text }]}>{title}</Text>
    {detail ? <Text style={[typography.caption, { color: colors.muted }]}>{detail}</Text> : null}
  </View>;
}

export function FinanceHero({ children }: { children: ReactNode }) {
  const { colors } = useAppTheme();
  return <Panel style={{ gap: spacing.md, backgroundColor: colors.feedback.info.surface, borderColor: colors.feedback.info.border }}>{children}</Panel>;
}

export function FinanceMetric({ label, value, note, color, artwork, aside }: {
  label: string; value: string; note?: string; color?: string; artwork?: AppArtworkName; aside?: ReactNode;
}) {
  const { colors } = useAppTheme();
  return <View style={styles.row}>
    <View style={[styles.grow, { gap: spacing.xs }]}>
      <Text style={[typography.body, { color: colors.muted }]}>{label}</Text>
      <Text style={[typography.display, { color: colors.text, fontVariant: ['tabular-nums'] }]}>{value}</Text>
      {note ? <Text style={[typography.body, { color: color ?? colors.muted }]}>{note}</Text> : null}
    </View>
    {aside ?? (artwork ? <AppArtwork name={artwork} size={78} /> : null)}
  </View>;
}

export function FinancePair({ left, right }: { left: { label: string; value: string }; right: { label: string; value: string } }) {
  const { colors } = useAppTheme();
  return <View style={[styles.row, styles.divider, { borderColor: colors.softBorder }]}>
    {[left, right].map((entry, index) => <View key={entry.label} style={[styles.grow, { gap: spacing.xs },
      index === 1 && { borderLeftWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder, paddingLeft: spacing.sm }]}>
      <Text style={[typography.caption, { color: colors.muted }]}>{entry.label}</Text>
      <Text style={[typography.contentHeading, { color: colors.text, fontVariant: ['tabular-nums'] }]}>{entry.value}</Text>
    </View>)}
  </View>;
}

export function FinanceFacts({ entries }: { entries: readonly { label: string; value: string; color?: string }[] }) {
  const { colors } = useAppTheme();
  return <View>{entries.map(({ label, value, color }, index) => <View key={label} style={[styles.row, styles.fact,
    index > 0 && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }]}>
    <Text style={[typography.body, styles.grow, { color: colors.muted }]}>{label}</Text>
    <Text style={[typography.compactLabel, styles.right, { color: color ?? colors.text }]}>{value}</Text>
  </View>)}</View>;
}

export function FinanceLink({ title, detail, amount, caption, color, artwork, onPress, divided }: {
  title: string; detail?: string; amount?: string; caption?: string; color?: string; artwork: AppArtworkName; onPress: () => void; divided?: boolean;
}) {
  const { colors } = useAppTheme();
  const interact = useSessionInteraction();
  return <Pressable accessibilityRole="button" accessibilityLabel={[title, detail, amount, caption].filter(Boolean).join(', ')}
    onPress={() => { interact(); onPress(); }}
    style={({ pressed }) => [styles.row, styles.link, divided && { borderTopWidth: StyleSheet.hairlineWidth, borderColor: colors.softBorder }, pressed && { opacity: 0.75 }]}>
    <AppArtwork name={artwork} size={40} />
    <View style={[styles.grow, { gap: spacing.xs }]}>
      <Text style={[typography.contentHeading, { color: colors.text }]}>{title}</Text>
      {detail ? <Text style={[typography.caption, { color: colors.muted }]}>{detail}</Text> : null}
    </View>
    {amount || caption ? <View style={{ flexShrink: 1, maxWidth: '46%', alignItems: 'flex-end', gap: spacing.xs }}>
      {amount ? <Text style={[typography.contentHeading, styles.right, { color: color ?? colors.text }]}>{amount}</Text> : null}
      {caption ? <Text style={[typography.caption, styles.right, { color: colors.muted }]}>{caption}</Text> : null}
    </View> : null}
    <ControlIcon name="chevron-right" color={colors.muted} size={18} />
  </Pressable>;
}

/** Compact ring for the loan summary card; amounts remain available as text. */
export function FinanceRing({ segments, label, children }: { segments: readonly { fraction: number; color: string }[]; label: string; children?: ReactNode }) {
  const { colors } = useAppTheme();
  const circumference = 2 * Math.PI * 34;
  let drawn = 0;
  return <View accessible accessibilityLabel={label} style={styles.ring}>
    <Svg width={88} height={88} viewBox="0 0 88 88" accessible={false}>
      <Circle cx={44} cy={44} r={34} stroke={colors.offset} strokeWidth={9} fill="none" />
      {segments.map(({ fraction, color }, index) => {
        const length = Math.min(circumference - drawn, circumference * Math.max(0, Math.min(1, fraction)));
        const offset = -drawn;
        drawn += length;
        return length > 0 ? <Circle key={index} cx={44} cy={44} r={34} stroke={color} strokeWidth={9} fill="none"
          strokeDasharray={length === circumference ? undefined : [length, circumference - length]}
          strokeDashoffset={offset} transform="rotate(-90 44 44)" /> : null;
      })}
    </Svg>
    <View style={styles.ringCenter} accessibilityElementsHidden importantForAccessibility="no-hide-descendants">{children}</View>
  </View>;
}

export const financeCardStyles = StyleSheet.create({
  stack: { gap: spacing.md },
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  grow: { flex: 1, minWidth: 0 },
});
const styles = StyleSheet.create({
  row: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  grow: { flex: 1, minWidth: 0 },
  right: { flexShrink: 1, textAlign: 'right', fontVariant: ['tabular-nums'] },
  divider: { borderTopWidth: StyleSheet.hairlineWidth, paddingTop: spacing.md, alignItems: 'flex-start' },
  fact: { paddingVertical: spacing.sm },
  link: { minHeight: 52, paddingVertical: spacing.sm },
  ring: { width: 88, height: 88, flexShrink: 0, position: 'relative' },
  ringCenter: { position: 'absolute', top: 0, bottom: 0, left: 0, right: 0, alignItems: 'center', justifyContent: 'center' },
});
