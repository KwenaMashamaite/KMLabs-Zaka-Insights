import { Image, StyleSheet, Text, View } from 'react-native';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { radius, spacing, typography } from '../../../../theme/layoutTokens';
import { introExamples, IntroSlideId } from '../../models/introSlides';

interface IntroIllustrationProps {
  slide: IntroSlideId;
  colors: AppColors;
  themeMode: ThemeMode;
  width: number;
  height: number;
}

export function IntroIllustration({ slide, colors, themeMode, width, height }: IntroIllustrationProps) {
  const { transactions, budgets, insights } = introExamples;
  const card = { backgroundColor: colors.surface, borderColor: colors.softBorder };

  return (
    <View style={[styles.frame, { minHeight: height, paddingTop: slide === 'transactions' ? Math.round(height * 0.36) : 0, backgroundColor: slide === 'budgets' ? colors.informationSurface : colors.surfaceRaised }]}>
      {slide === 'transactions' ? (
        <>
          <Image
            source={require('../../../../../assets/screen-backdrop-dark.png')}
            resizeMode="cover"
            style={{ position: 'absolute', width, height: width * 1672 / 940, top: -width * 0.12, left: 0 }}
          />
          {themeMode === 'light' ? <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.background, opacity: 0.66 }]} /> : null}
          <View
            accessible
            accessibilityLabel={`Example bank statement. ${transactions.caption}. ${transactions.category}, ${transactions.amount}.`}
            style={[styles.card, styles.transactionCard, card]}
          >
            <View style={styles.statementHeader}>
              <View style={[styles.iconTile, { backgroundColor: colors.informationSurface }]}>
                <ControlIcon name="receipt" size={17} color={colors.informationText} />
              </View>
              <View style={styles.statementLabels}>
                <Text style={[styles.cardTitle, { color: colors.text }]}>{transactions.title}</Text>
                <Text style={[styles.cardCaption, { color: colors.muted }]}>{transactions.caption}</Text>
              </View>
            </View>
            <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            <View style={styles.sampleRow}>
              <Text style={[styles.sampleValue, { color: colors.text }]}>{transactions.category}</Text>
              <Text style={[styles.sampleValue, { color: colors.text }]}>{transactions.amount}</Text>
            </View>
          </View>
        </>
      ) : null}
      {slide === 'budgets' ? (
        <>
          <Image
            source={require('../../../../../assets/intro-budget-jar.webp')}
            resizeMode="contain"
            style={[styles.jar, { height: Math.max(64, height * 0.44) }]}
          />
          <View
            accessible
            accessibilityLabel={`Example ${budgets.title}. ${budgets.remaining}. ${budgets.category}, ${budgets.spent}.`}
            style={[styles.card, styles.budgetCard, card]}
          >
            <Text style={[styles.cardTitle, { color: colors.text }]}>{budgets.title}</Text>
            <Text style={[styles.budgetTitle, { color: colors.text }]}>{budgets.remaining}</Text>
            <View
              accessibilityElementsHidden
              importantForAccessibility="no-hide-descendants"
              style={[styles.budgetTrack, { backgroundColor: colors.softBorder }]}
            >
              <View style={[styles.budgetFill, { backgroundColor: colors.positive }]} />
            </View>
            <View style={styles.sampleRow}>
              <Text style={[styles.cardCaption, { color: colors.muted }]}>{budgets.category}</Text>
              <Text style={[styles.sampleValue, { color: colors.text }]}>{budgets.spent}</Text>
            </View>
          </View>
        </>
      ) : null}
      {slide === 'insights' ? (
        <View
          accessible
          accessibilityLabel="December cash flow. Illustrative monthly overview comparing money in and money out."
          style={[styles.card, styles.chartCard, card]}
        >
          <Text style={[styles.cardTitle, { color: colors.text }]}>{insights.title}</Text>
          <View style={[styles.chart, { height: Math.max(65, height * 0.43), borderBottomColor: colors.softBorder }]}>
            {insights.bars.map((bar, group) => (
              <View key={group} style={styles.barGroup}>
                <View style={[styles.bar, { backgroundColor: colors.positive, height: bar.income }]} />
                <View style={[styles.bar, { backgroundColor: colors.informationText, height: bar.expense }]} />
              </View>
            ))}
          </View>
          <View style={styles.legend}>
            <Text style={[styles.cardCaption, { color: colors.positive }]}>● {insights.income}</Text>
            <Text style={[styles.cardCaption, { color: colors.informationText }]}>● {insights.expense}</Text>
          </View>
          <Text style={[styles.cardCaption, { color: colors.muted }]}>{insights.caption}</Text>
        </View>
      ) : null}
    </View>
  );
}

const styles = StyleSheet.create({
  frame: { borderRadius: radius.xl, overflow: 'hidden', justifyContent: 'flex-end' },
  card: { borderRadius: radius.lg, borderWidth: 1, padding: spacing.md },
  transactionCard: { margin: spacing.md },
  budgetCard: { marginHorizontal: spacing.md, marginBottom: spacing.md },
  statementHeader: { flexDirection: 'row', alignItems: 'center', gap: spacing.sm },
  statementLabels: { flex: 1, gap: spacing.xs },
  iconTile: { height: 32, width: 32, borderRadius: radius.sm, alignItems: 'center', justifyContent: 'center' },
  jar: { alignSelf: 'center', width: '65%' },
  cardTitle: { ...typography.body, fontWeight: '800' },
  cardCaption: { ...typography.caption },
  sampleRow: { flexDirection: 'row', flexWrap: 'wrap', alignItems: 'baseline', justifyContent: 'space-between', columnGap: spacing.md, rowGap: spacing.xs },
  sampleValue: { ...typography.caption, fontWeight: '800' },
  budgetTitle: { fontSize: 20, fontWeight: '900', marginTop: spacing.xs },
  budgetTrack: { height: 5, borderRadius: radius.round, marginVertical: spacing.sm, overflow: 'hidden' },
  budgetFill: { width: '56%', height: '100%', borderRadius: radius.round },
  divider: { height: StyleSheet.hairlineWidth, marginVertical: spacing.sm },
  chartCard: { flexGrow: 1, margin: spacing.md, gap: spacing.sm },
  chart: { flexDirection: 'row', alignItems: 'flex-end', justifyContent: 'space-around', borderBottomWidth: 1 },
  barGroup: { flex: 1, height: '100%', flexDirection: 'row', alignItems: 'flex-end', justifyContent: 'center', gap: 3 },
  bar: { width: '25%', borderTopLeftRadius: 3, borderTopRightRadius: 3 },
  legend: { flexDirection: 'row', flexWrap: 'wrap', columnGap: spacing.lg, rowGap: spacing.xs },
});
