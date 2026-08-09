import * as Google from 'expo-auth-session/providers/google';
import * as WebBrowser from 'expo-web-browser';
import { useMemo } from 'react';
import { GOOGLE_ANDROID_CLIENT_ID, GOOGLE_WEB_CLIENT_ID, isGoogleAuthConfigured } from '../../../config/googleAuthConfig';

WebBrowser.maybeCompleteAuthSession();

export function useGoogleAuth() {
  const [request, response, promptAsync] = Google.useIdTokenAuthRequest({
    androidClientId: GOOGLE_ANDROID_CLIENT_ID || 'not-configured',
    webClientId: GOOGLE_WEB_CLIENT_ID || 'not-configured',
  });

  const idToken = useMemo(() => {
    if (!response || response.type !== 'success') {
      return null;
    }

    return response.params.id_token || response.authentication?.idToken || null;
  }, [response]);

  return {
    isConfigured: isGoogleAuthConfigured,
    isReady: request !== null,
    idToken,
    promptAsync,
  };
}
