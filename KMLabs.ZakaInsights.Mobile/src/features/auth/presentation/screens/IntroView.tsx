import { useCallback } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { radius, spacing } from '../../../../theme/layoutTokens';
import { AuthStackNavigation, IntroDestination } from '../../models/AuthNavigation';
import { introSlides } from '../../models/introSlides';
import { useIntroViewModel } from '../../viewmodels/useIntroViewModel';
import { AuthMessage } from '../components/AuthMessage';
import { IntroHeader } from '../components/IntroHeader';
import { IntroSlide } from '../components/IntroSlide';
import { StartupLayout } from '../components/StartupLayout';
import { AuthScreenProps } from './AuthScreenProps';

interface IntroViewProps extends AuthScreenProps {
  destination: IntroDestination;
}

export function IntroView({ colors, styles: authStyles, themeMode, destination }: IntroViewProps) {
  const navigation = useNavigation<AuthStackNavigation>();
  const onExit = useCallback((next: IntroDestination) => navigation.replace(next), [navigation]);
  const viewModel = useIntroViewModel(destination, onExit);
  const isLast = viewModel.page === introSlides.length - 1;
  const illustrationHeight = Math.max(150, Math.min(viewModel.height * 0.31, 245));

  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <IntroHeader colors={colors} disabled={viewModel.isSaving} onSkip={() => void viewModel.finish('continue')} />
      <View
        style={styles.carousel}
        onLayout={(event) => {
          const width = event.nativeEvent.layout.width;
          if (width > 0) {
            viewModel.setWidth(width);
          }
        }}
      >
        <ScrollView
          ref={viewModel.scrollRef}
          horizontal
          pagingEnabled
          directionalLockEnabled
          nestedScrollEnabled
          showsHorizontalScrollIndicator={false}
          onScroll={viewModel.onScroll}
          onScrollBeginDrag={viewModel.onScrollBeginDrag}
          scrollEventThrottle={16}
        >
          {introSlides.map((slide, index) => (
            <IntroSlide
              key={slide.id}
              slide={slide}
              index={index}
              width={viewModel.width}
              height={illustrationHeight}
              active={index === viewModel.page}
              colors={colors}
              themeMode={themeMode}
            />
          ))}
        </ScrollView>
      </View>
      <View style={styles.footer}>
        <View accessible accessibilityLabel={`Page ${viewModel.page + 1} of ${introSlides.length}`} style={styles.indicator}>
          {introSlides.map((slide, index) => (
            <View
              key={slide.id}
              style={[
                styles.dot,
                { backgroundColor: index === viewModel.page ? colors.text : colors.offset },
                index === viewModel.page && styles.activeDot,
              ]}
            />
          ))}
        </View>
        <AuthMessage styles={authStyles} type="error" message={viewModel.error} />
        <ActionButton
          label={isLast ? 'Get started' : 'Next'}
          busy={viewModel.isSaving}
          onPress={() => isLast ? void viewModel.finish('continue') : viewModel.goToPage(viewModel.page + 1)}
        />
        {viewModel.page === 0 ? (
          <ActionButton
            label="Sign in"
            accessibilityLabel="Sign in to an existing account"
            variant="text"
            disabled={viewModel.isSaving}
            onPress={() => void viewModel.finish('sign-in')}
          />
        ) : (
          <ActionButton label="Back" variant="text" disabled={viewModel.isSaving} onPress={() => viewModel.goToPage(viewModel.page - 1)} />
        )}
      </View>
    </StartupLayout>
  );
}

const styles = StyleSheet.create({
  carousel: { flex: 1 },
  footer: { paddingHorizontal: spacing.screen, paddingBottom: spacing.sm, gap: spacing.xs },
  indicator: { alignItems: 'center', justifyContent: 'center', flexDirection: 'row', gap: spacing.sm, paddingVertical: spacing.md },
  dot: { width: 7, height: 7, borderRadius: radius.round },
  activeDot: { width: 22 },
});
