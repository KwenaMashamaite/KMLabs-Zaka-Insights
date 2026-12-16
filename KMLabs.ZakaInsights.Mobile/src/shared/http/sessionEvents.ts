import { AppError } from '../errors/AppError';

type TokenProvider = (origin: string, rejected?: string) => Promise<string>;
let provider: TokenProvider | undefined;

/** The session owner, not the transport or an individual request, controls expiry and navigation. */
export const sessionEvents = {
  registerTokenProvider(resolve: TokenProvider): () => void {
    provider = resolve;
    return () => { if (provider === resolve) provider = undefined; };
  },

  getAccessToken(origin: string, rejected?: string): Promise<string> {
    return provider ? provider(origin, rejected) : Promise.reject(new AppError('cancelled'));
  },
};
