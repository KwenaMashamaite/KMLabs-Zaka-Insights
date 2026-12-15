import { Pressable, StyleSheet, View } from 'react-native';
import { AppColors } from '../../../../theme/appTheme';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { ControlIcon } from '../../../../shared/components/ControlIcon';
import { getIntroPageControls, introSlides } from '../../models/introSlides';

interface IntroPagerProps {
  colors: AppColors;
  page: number;
  disabled: boolean;
  onPageChange: (page: number) => void;
}

export function IntroPager({ colors, page, disabled, onPageChange }: IntroPagerProps) {
  const { previous, next } = getIntroPageControls(page);

  return (
    <View style={styles.pager}>
      <PagerArrow direction="previous" destination={previous} colors={colors} disabled={disabled} onPageChange={onPageChange} />
      <View accessible accessibilityLabel={`Page ${page + 1} of ${introSlides.length}`} style={styles.indicator}>
        {introSlides.map((slide, index) => (
          <View
            key={slide.id}
            style={[
              styles.dot,
              { backgroundColor: index === page ? colors.text : colors.offset },
              index === page && styles.activeDot,
            ]}
          />
        ))}
      </View>
      <PagerArrow direction="next" destination={next} colors={colors} disabled={disabled} onPageChange={onPageChange} />
    </View>
  );
}

interface PagerArrowProps extends Pick<IntroPagerProps, 'colors' | 'disabled' | 'onPageChange'> {
  direction: 'previous' | 'next';
  destination: number | null;
}

function PagerArrow({ direction, destination, colors, disabled, onPageChange }: PagerArrowProps) {
  if (destination === null) {
    return <View style={styles.arrow} />;
  }

  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={direction === 'previous' ? 'Previous slide' : 'Next slide'}
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={() => onPageChange(destination)}
      style={({ pressed }) => [styles.arrow, (pressed || disabled) && styles.dimmed]}
    >
      <View style={direction === 'previous' ? styles.previousIcon : undefined}>
        <ControlIcon name="chevron-right" color={colors.text} />
      </View>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  pager: { alignItems: 'center', justifyContent: 'center', flexDirection: 'row', gap: spacing.sm },
  arrow: { width: 48, height: 48, alignItems: 'center', justifyContent: 'center' },
  previousIcon: { transform: [{ rotate: '180deg' }] },
  dimmed: { opacity: 0.55 },
  indicator: { alignItems: 'center', justifyContent: 'center', flexDirection: 'row', gap: spacing.sm },
  dot: { width: 7, height: 7, borderRadius: radius.round },
  activeDot: { width: 22 },
});
