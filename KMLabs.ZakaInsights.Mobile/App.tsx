import { RootNavigator } from './src/application/navigation/RootNavigator';
import { useAuthViewModel } from './src/features/auth';
import { AppThemeProvider } from './src/theme/AppThemeProvider';

function AppContent() {
  const authViewModel = useAuthViewModel();

  return <RootNavigator authViewModel={authViewModel} />;
}

export default function App() {
  return (
    <AppThemeProvider>
      <AppContent />
    </AppThemeProvider>
  );
}
