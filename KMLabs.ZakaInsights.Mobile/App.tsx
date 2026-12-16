import { InactivityTimeoutProvider } from './src/features/settings/viewmodels/useInactivityTimeout';
import { ConnectivityProvider } from './src/shared/connectivity/ConnectivityProvider';
import { RootNavigator } from './src/application/navigation/RootNavigator';
import { AppThemeProvider } from './src/theme/AppThemeProvider';
import { SafeAreaProvider } from 'react-native-safe-area-context';

function AppContent() {
  return <RootNavigator />;
}

export default function App() {
  return (
    <SafeAreaProvider>
      <AppThemeProvider>
        <ConnectivityProvider><InactivityTimeoutProvider><AppContent /></InactivityTimeoutProvider></ConnectivityProvider>
      </AppThemeProvider>
    </SafeAreaProvider>
  );
}
