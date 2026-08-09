import { createNativeStackNavigator } from '@react-navigation/native-stack';
import { AuthSession } from '../../auth/models/AuthSession';
import { SalaryNavigator } from '../../salary/presentation/SalaryNavigator';
import { UploadsView } from '../../uploads/presentation/UploadsView';
import { MoreStackParamList } from '../navigation/MoreNavigation';

const Stack = createNativeStackNavigator<MoreStackParamList>();

interface MoreNavigatorProps {
  session: AuthSession;
}

export function MoreNavigator({ session }: MoreNavigatorProps) {
  return (
    <Stack.Navigator initialRouteName="Uploads" screenOptions={{ animation: 'slide_from_right', headerShown: false }}>
      <Stack.Screen name="Uploads">
        {() => <UploadsView session={session} />}
      </Stack.Screen>
      <Stack.Screen name="Salary">
        {() => <SalaryNavigator session={session} />}
      </Stack.Screen>
    </Stack.Navigator>
  );
}
