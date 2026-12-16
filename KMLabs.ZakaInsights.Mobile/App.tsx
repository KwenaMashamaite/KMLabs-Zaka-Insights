import { AppLayout } from 'kmlabs.components.reactnative';
import { InactivityTimeoutProvider } from './src/features/settings/viewmodels/useInactivityTimeout';
import { ConnectivityProvider } from './src/shared/connectivity/ConnectivityProvider';
import { RootNavigator } from './src/application/navigation/RootNavigator';
import { colorsForMode, themePersistence } from './src/theme/AppThemeProvider';

export default function App() {
  return (
    <AppLayout colorsForMode={colorsForMode} persistence={themePersistence}>
      <ConnectivityProvider>
        <InactivityTimeoutProvider><RootNavigator /></InactivityTimeoutProvider>
      </ConnectivityProvider>
    </AppLayout>
  );
}
