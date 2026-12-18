import { ReactNode } from 'react';
import { StatusBar } from 'react-native';
import { ScreenFrame } from 'kmlabs.components.reactnative';
import { ScreenBackdrop } from '../../../../shared/components/ScreenBackdrop';
import { AppColors } from '../../../../theme/appTheme';
import { ThemeMode } from '../../../../theme/ThemeMode';

interface StartupLayoutProps {
  colors: AppColors;
  themeMode: ThemeMode;
  children: ReactNode;
  backdrop?: ReactNode;
}

export function StartupLayout({ themeMode, children, backdrop }: StartupLayoutProps) {
  return (
    <ScreenFrame edges={['top', 'right', 'bottom', 'left']} scroll={false} fixedStyle={{ flex: 1 }}
      backdrop={backdrop ?? (themeMode === 'light' ? <ScreenBackdrop /> : undefined)} chrome={<StatusBar backgroundColor="transparent" translucent
        barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />}>
      {children}
    </ScreenFrame>
  );
}
