import { AuthScreenProps } from './AuthScreenProps';
import { StartupLayout } from '../components/StartupLayout';
import { StartupProgress } from '../components/StartupProgress';
import { useSplashViewModel } from '../../viewmodels/useSplashViewModel';

interface SplashViewProps extends AuthScreenProps {
  onComplete: () => void;
}

export function SplashView({ colors, themeMode, onComplete }: SplashViewProps) {
  useSplashViewModel(onComplete);

  return (
    <StartupLayout colors={colors} themeMode={themeMode}>
      <StartupProgress colors={colors} />
    </StartupLayout>
  );
}
