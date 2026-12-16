import * as SecureStore from 'expo-secure-store';

const activityPreferenceKey = 'financial_chat_show_activity';

export async function readChatActivityPreference(): Promise<boolean> {
  return (await SecureStore.getItemAsync(activityPreferenceKey)) === 'true';
}

export function saveChatActivityPreference(value: boolean): Promise<void> {
  return SecureStore.setItemAsync(activityPreferenceKey, String(value));
}
