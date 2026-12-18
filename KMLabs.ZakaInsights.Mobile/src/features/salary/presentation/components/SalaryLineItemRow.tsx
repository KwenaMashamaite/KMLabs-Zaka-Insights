import { Image, StyleSheet, Text, View, type ImageSourcePropType } from 'react-native';
import { AppArtwork, type AppArtworkName } from '../../../../shared/components/AppArtwork';
import { useAppTheme } from '../../../../theme/AppThemeProvider';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { formatCurrency } from '../../viewmodels/salaryPayslipList';

const lineArtwork = {
  pension: require('../../../../../assets/budget-icons/retirement.webp'),
  insurance: require('../../../../../assets/budget-icons/insurance.webp'),
  funeral: require('../../../../../assets/budget-icons/funeral-cover.webp'),
  health: require('../../../../../assets/budget-icons/medical-aid.webp'),
  tax: require('../../../../../assets/budget-icons/taxes.webp'),
  bonus: require('../../../../../assets/budget-icons/bonus.webp'),
} satisfies Record<string, ImageSourcePropType>;

function resolveLineArtwork(label: string): ImageSourcePropType | undefined {
  if (/funeral/i.test(label)) return lineArtwork.funeral;
  if (/provident|pension|retirement/i.test(label)) return lineArtwork.pension;
  if (/disability|group life|insurance/i.test(label)) return lineArtwork.insurance;
  if (/medical|healthcare/i.test(label)) return lineArtwork.health;
  if (/\bpaye\b|\buif\b|\btax\b/i.test(label)) return lineArtwork.tax;
  if (/bonus/i.test(label)) return lineArtwork.bonus;
  return undefined;
}

interface SalaryLineItemRowProps {
  label: string;
  amount: number;
  description?: string | null;
  artwork?: AppArtworkName;
  marker?: string;
  divided?: boolean;
}

export function SalaryLineItemRow({ label, amount, description, artwork, marker, divided }: SalaryLineItemRowProps) {
  const { colors } = useAppTheme();
  const source = artwork ? undefined : resolveLineArtwork(label);

  return (
    <View style={[styles.row, divided && { borderTopColor: colors.softBorder, borderTopWidth: StyleSheet.hairlineWidth }]}>
      <View style={styles.leading}>
        {source ? <Image source={source} resizeMode="contain" accessible={false} accessibilityElementsHidden
          importantForAccessibility="no" style={styles.image} /> : <AppArtwork name={artwork ?? 'receipt'} size={32} />}
        <View style={styles.copy}>
          <Text style={[typography.body, { color: colors.text }]}>{label}</Text>
          {description ? (
            <View style={styles.description}>
              {marker ? <View accessible={false} style={[styles.dot, { backgroundColor: marker }]} /> : null}
              <Text style={[typography.caption, styles.descriptionText, { color: colors.muted }]}>{description}</Text>
            </View>
          ) : null}
        </View>
      </View>
      <Text style={[marker ? typography.compactLabel : typography.body, styles.amount, { color: colors.text }]}>
        {formatCurrency(amount)}
      </Text>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'center', columnGap: spacing.md,
    rowGap: spacing.xs, paddingVertical: spacing.sm },
  leading: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm, flexGrow: 1, flexShrink: 1, flexBasis: '55%', minWidth: 0 },
  copy: { flex: 1, minWidth: 0, gap: spacing.xs },
  image: { width: 32, height: 32, flexShrink: 0 },
  description: { flexDirection: 'row', alignItems: 'center', gap: spacing.xs },
  descriptionText: { flexShrink: 1 },
  dot: { width: 7, height: 7, borderRadius: radius.round },
  amount: { flexShrink: 1, marginLeft: 'auto', textAlign: 'right', fontVariant: ['tabular-nums'] },
});
