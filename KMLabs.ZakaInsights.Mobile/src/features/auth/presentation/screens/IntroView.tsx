import { useCallback } from 'react';
import { ScrollView, StyleSheet, View } from 'react-native';
import { useNavigation } from '@react-navigation/native';
import { ActionButton } from '../../../../shared/components/ActionButton';
import { spacing } from '../../../../theme/layoutTokens';
import { AuthStackNavigation, IntroDestination } from '../../models/AuthNavigation';
import { getIntroPageControls, introSlides } from '../../models/introSlides';
import { useIntroViewModel } from '../../viewmodels/useIntroViewModel';
import { AuthMessage } from '../components/AuthMessage';
import { IntroHeader } from '../components/IntroHeader';
import { IntroPager } from '../components/IntroPager';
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
  const { showGetStarted } = getIntroPageControls(viewModel.page);
  const illustrationHeight = Math.max(150, Math.min(viewModel.height * 0.31, 245));

  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <IntroHeader colors={colors} />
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
          scrollEnabled={!viewModel.isSaving}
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
        <IntroPager colors={colors} page={viewModel.page} disabled={viewModel.isSaving} onPageChange={viewModel.goToPage} />
        <AuthMessage styles={authStyles} type="error" message={viewModel.error} />
        {showGetStarted ? (
          <ActionButton label="Get started" busy={viewModel.isSaving} onPress={() => void viewModel.finish()} />
        ) : null}
      </View>
    </StartupLayout>
  );
}

const styles = StyleSheet.create({
  carousel: { flex: 1 },
  footer: { paddingHorizontal: spacing.screen, paddingBottom: spacing.sm, gap: spacing.xs },
});
