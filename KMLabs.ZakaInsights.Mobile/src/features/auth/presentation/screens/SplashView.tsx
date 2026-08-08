import { StatusBar } from 'expo-status-bar';
import { SafeAreaView, Text, View } from 'react-native';
import { AuthScreenProps } from './AuthScreenProps';
import { LogoMark } from '../components/LogoMark';

export function SplashView({ colors, styles, themeMode }: AuthScreenProps) {
  return (
    <SafeAreaView style={styles.safeArea}>
      <StatusBar style={themeMode === 'dark' ? 'light' : 'dark'} />
      <View style={styles.splash}>
        <LogoMark colors={colors} styles={styles} large />
        <Text style={styles.splashCaption}>Insights for every rand.</Text>
      </View>
    </SafeAreaView>
  );
}
