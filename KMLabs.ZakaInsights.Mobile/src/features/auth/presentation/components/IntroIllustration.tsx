import { Image, StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { IntroSlideId } from '../../models/introSlides';

interface IntroIllustrationProps {
  slide: IntroSlideId;
  colors: AppColors;
  themeMode: ThemeMode;
  width: number;
  height: number;
}

export function IntroIllustration({ slide, colors, themeMode, width, height }: IntroIllustrationProps) {
  return (
    <View
      accessibilityElementsHidden
      importantForAccessibility="no-hide-descendants"
      style={[styles.frame, { height, backgroundColor: slide === 'budgets' ? colors.informationSurface : colors.surfaceRaised }]}
    >
      {slide === 'transactions' ? (
        <>
          <Image
            source={require('../../../../../assets/screen-backdrop-dark.png')}
            resizeMode="cover"
            style={{ position: 'absolute', width, height: width * 1672 / 940, top: -width * 0.12, left: 0 }}
          />
          {themeMode === 'light' ? <View style={[StyleSheet.absoluteFill, { backgroundColor: colors.background, opacity: 0.66 }]} /> : null}
          <View style={[styles.transactionCard, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
            <Text style={[styles.cardTitle, { color: colors.text }]}>Bank statement</Text>
            <Text style={[styles.cardCaption, { color: colors.muted }]}>Import transactions</Text>
            <View style={[styles.divider, { backgroundColor: colors.softBorder }]} />
            <Text style={[styles.cardCaption, { color: colors.muted }]}>Spending by category</Text>
          </View>
        </>
      ) : null}
      {slide === 'budgets' ? (
        <>
          <Image
            source={require('../../../../../assets/intro-budget-jar.webp')}
            resizeMode="contain"
            style={styles.jar}
          />
          <View style={[styles.budgetCard, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
            <Text style={[styles.cardTitle, { color: colors.text }]}>Monthly budget</Text>
            <Text style={[styles.budgetTitle, { color: colors.text }]}>Track what’s left</Text>
            <View style={[styles.budgetLine, { backgroundColor: colors.positive }]} />
          </View>
        </>
      ) : null}
      {slide === 'insights' ? (
        <View style={[styles.chartCard, { backgroundColor: colors.surface, borderColor: colors.softBorder }]}>
          <Text style={[styles.cardTitle, { color: colors.text }]}>Cash flow overview</Text>
          <View style={[styles.chart, { borderBottomColor: colors.softBorder }]}>
            {chartBars.map((bar, group) => (
              <View key={group} style={styles.barGroup}>
                <View style={[styles.bar, { backgroundColor: colors.positive, height: bar.income }]} />
                <View style={[styles.bar, { backgroundColor: colors.informationText, height: bar.expense }]} />
              </View>
            ))}
          </View>
          <View style={styles.legend}>
            <Text style={[styles.cardCaption, { color: colors.positive }]}>● Money in</Text>
            <Text style={[styles.cardCaption, { color: colors.muted }]}>● Money out</Text>
          </View>
        </View>
      ) : null}
    </View>
  );
}

const chartBars = [
  { income: '62%', expense: '40%' },
  { income: '45%', expense: '28%' },
  { income: '88%', expense: '63%' },
  { income: '70%', expense: '49%' },
] as const;

const styles = StyleSheet.create({
  frame: { borderRadius: radius.xl, overflow: 'hidden', justifyContent: 'flex-end' },
  transactionCard: { margin: spacing.md, borderRadius: radius.lg, borderWidth: 1, padding: spacing.md },
  budgetCard: { margin: spacing.md, borderRadius: radius.lg, borderWidth: 1, padding: spacing.md },
  jar: { position: 'absolute', top: 0, alignSelf: 'center', width: '65%', height: '62%' },
  cardTitle: { fontSize: 12, fontWeight: '800' },
  cardCaption: { fontSize: 11, marginTop: spacing.xs },
  budgetTitle: { fontSize: 20, fontWeight: '900', marginTop: spacing.xs },
  budgetLine: { height: 4, borderRadius: radius.round, marginTop: spacing.sm },
  divider: { height: StyleSheet.hairlineWidth, marginVertical: spacing.sm },
  chartCard: { flex: 1, margin: spacing.lg, padding: spacing.md, borderRadius: radius.lg, borderWidth: 1 },
  chart: { flex: 1, flexDirection: 'row', alignItems: 'flex-end', justifyContent: 'space-around', borderBottomWidth: 1, marginVertical: spacing.sm },
  barGroup: { flex: 1, height: '100%', flexDirection: 'row', alignItems: 'flex-end', justifyContent: 'center', gap: 3 },
  bar: { width: '25%', borderTopLeftRadius: 3, borderTopRightRadius: 3 },
  legend: { flexDirection: 'row', flexWrap: 'wrap', gap: spacing.lg },
});
