import { ScrollView, StyleSheet, Text, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';
import { spacing, typography } from '../../../../theme/layoutTokens';
import { introSlides } from '../../models/introSlides';
import { IntroIllustration } from './IntroIllustration';

interface IntroSlideProps {
  slide: typeof introSlides[number];
  index: number;
  width: number;
  height: number;
  active: boolean;
  colors: AppColors;
  themeMode: ThemeMode;
}

export function IntroSlide({ slide, index, width, height, active, colors, themeMode }: IntroSlideProps) {
  const contentWidth = Math.max(1, width - spacing.screen * 2);

  return (
    <ScrollView
      accessibilityElementsHidden={!active}
      importantForAccessibility={active ? 'auto' : 'no-hide-descendants'}
      style={{ width }}
      contentContainerStyle={styles.content}
      showsVerticalScrollIndicator={false}
      nestedScrollEnabled
    >
      <IntroIllustration slide={slide.id} colors={colors} themeMode={themeMode} width={contentWidth} height={height} />
      <View style={styles.copy}>
        <Text style={[styles.eyebrow, { color: colors.muted }]}>
          {String(index + 1).padStart(2, '0')} / 03 · {slide.label.toUpperCase()}
        </Text>
        <Text accessibilityRole="header" style={[typography.heading, { color: colors.text }]}>{slide.title}</Text>
        <Text style={[typography.body, { color: colors.muted }]}>{slide.description}</Text>
      </View>
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  content: { paddingHorizontal: spacing.screen, paddingTop: spacing.sm, paddingBottom: spacing.lg },
  copy: { gap: spacing.sm, marginTop: spacing.xl },
  eyebrow: { fontSize: 11, fontWeight: '800', letterSpacing: 1.3 },
});
