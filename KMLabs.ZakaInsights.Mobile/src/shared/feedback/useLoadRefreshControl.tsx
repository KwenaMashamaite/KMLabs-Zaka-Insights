import { RefreshControl } from 'react-native';
import { useAppTheme } from '../../theme/AppThemeProvider';
import { LoadActivity } from './LoadController';

export function useLoadRefreshControl(activity: LoadActivity, onRefresh: () => void) {
  const { colors } = useAppTheme();

  return (
    <RefreshControl
      colors={[colors.text]}
      onRefresh={onRefresh}
      refreshing={activity === 'refresh'}
      tintColor={colors.text}
    />
  );
}
