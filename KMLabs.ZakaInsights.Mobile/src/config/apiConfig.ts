const configuredApiUrl = process.env.EXPO_PUBLIC_API_BASE_URL?.trim();

export const API_BASE_URL = (
  configuredApiUrl || 'http://192.168.1.100:5261'
).replace(/\/$/, '');
