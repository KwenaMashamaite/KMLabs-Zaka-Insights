import { StatusBar, Text, View } from 'react-native';
import { SafeAreaView } from 'react-native-safe-area-context';
import { AuthScreenProps } from './AuthScreenProps';
import { LogoMark } from '../components/LogoMark';
import { useSplashViewModel } from '../../viewmodels/useSplashViewModel';

interface SplashViewProps extends AuthScreenProps {
  onComplete: () => void;
}

export function SplashView({ colors, styles, themeMode, onComplete }: SplashViewProps) {
  useSplashViewModel(onComplete);

  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar backgroundColor={colors.background} barStyle={themeMode === 'dark' ? 'light-content' : 'dark-content'} />
      <View style={styles.splash}>
        <LogoMark colors={colors} styles={styles} large />
        <Text style={styles.splashTitle}>ZakaInsights</Text>
        <Text style={styles.splashCaption}>Your money. Clearer.</Text>
        <Text style={styles.splashTrust}>PRIVATE · SECURE · YOURS</Text>
      </View>
    </SafeAreaView>
  );
}
