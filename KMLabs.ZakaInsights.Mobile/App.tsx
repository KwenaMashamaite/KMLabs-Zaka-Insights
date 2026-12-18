import { AppLayout, type MobileBrand } from 'kmlabs.components.reactnative';
import { InactivityTimeoutProvider } from './src/features/settings/viewmodels/useInactivityTimeout';
import { ConnectivityProvider } from './src/shared/connectivity/ConnectivityProvider';
import { RootNavigator } from './src/application/navigation/RootNavigator';
import { appBackdrop } from './src/theme/appBackdrop';
import { colorsForMode, themePersistence } from './src/theme/AppThemeProvider';

const brand: MobileBrand = { backdrops: appBackdrop };

export default function App() {
  return (
    <AppLayout brand={brand} colorsForMode={colorsForMode} persistence={themePersistence}>
      <ConnectivityProvider>
        <InactivityTimeoutProvider><RootNavigator /></InactivityTimeoutProvider>
      </ConnectivityProvider>
    </AppLayout>
  );
}
