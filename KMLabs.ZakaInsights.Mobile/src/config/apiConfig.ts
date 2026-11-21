const configuredApiUrl = process.env.EXPO_PUBLIC_API_BASE_URL?.trim();

if (!configuredApiUrl) {
  throw new Error(
    'EXPO_PUBLIC_API_BASE_URL is not set. Define it in .env for local development, ' +
      'or as an EAS environment variable for cloud builds.',
  );
}

export const API_BASE_URL = configuredApiUrl.replace(/\/$/, '');
