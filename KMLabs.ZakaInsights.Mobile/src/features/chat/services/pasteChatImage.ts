import { getImageAsync } from 'expo-clipboard';
import { Platform } from 'react-native';
import { clipboardChatAttachment } from '../viewmodels/chatAttachments';

export const canPasteChatImage = Platform.OS === 'ios' || Platform.OS === 'android';

export async function pasteChatImage() {
  if (!canPasteChatImage) return undefined;
  const image = await getImageAsync({ format: 'png' });
  return image ? clipboardChatAttachment(image.data) : undefined;
}
