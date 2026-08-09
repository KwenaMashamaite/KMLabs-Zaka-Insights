const configuredApiUrl = process.env.EXPO_PUBLIC_API_BASE_URL?.trim();

export const API_BASE_URL = (
  configuredApiUrl || 'https://jab-vastness-litigate.ngrok-free.dev'
).replace(/\/$/, '');
