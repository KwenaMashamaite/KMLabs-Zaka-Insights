import { errorMessageOf } from '../../../shared/errors/errors';
import { useEffect, useRef, useState } from 'react';
import { IUploadsApiClient } from '../services/IUploadsApiClient';
import { documentPasswordPayload, validateDocumentPassword } from './documentPasswordRules';

export function useDocumentPasswordViewModel(client: IUploadsApiClient, required: boolean) {
  const [current, setCurrent] = useState('');
  const [password, setPassword] = useState('');
  const [confirmation, setConfirmation] = useState('');
  const [reprotect, setReprotect] = useState(true);
  const [otpSent, setOtpSent] = useState(false);
  const [activity, setActivity] = useState<'saving' | 'requesting-code' | null>(null);
  const [error, setError] = useState<string | null>(null);
  const inFlight = useRef<AbortController | null>(null);
  const validation = validateDocumentPassword(password, confirmation, required, current);
  const canSave = !activity && !Object.values(validation).some(Boolean);

  useEffect(() => () => inFlight.current?.abort(), []);

  async function run<T>(kind: Exclude<typeof activity, null>, work: (signal: AbortSignal) => Promise<T>): Promise<T | undefined> {
    if (inFlight.current) return undefined;
    const controller = new AbortController();
    inFlight.current = controller;
    setActivity(kind);
    setError(null);
    try {
      const result = await work(controller.signal);
      return controller.signal.aborted ? undefined : result;
    } catch (failure) {
      if (!controller.signal.aborted) {
        setError(errorMessageOf(failure, kind === 'saving' ? 'Couldn’t save the document password. Try again.'
          : 'Couldn’t send the one-time code. Try again.') || null);
      }
      return undefined;
    } finally {
      inFlight.current = null;
      if (!controller.signal.aborted) setActivity(null);
    }
  }

  async function save(): Promise<boolean> {
    const payload = documentPasswordPayload(password, confirmation, required, current, reprotect);
    if (!payload || !canSave) return false;
    const result = await run('saving', async (signal) => {
      const status = await client.updateDocumentPassword(payload, signal);
      if (status.isSet !== true) throw new Error('Password setup was not confirmed.');
      return true;
    });
    if (!result) return false;
    setPassword('');
    setConfirmation('');
    setCurrent('');
    return true;
  }

  async function requestOtp(): Promise<void> {
    if (required || inFlight.current) return;
    setOtpSent(false);
    const result = await run('requesting-code', async (signal) => {
      await client.requestDocumentPasswordResetCode(signal);
      return true;
    });
    if (result) setOtpSent(true);
  }

  return { current, password, confirmation, reprotect, otpSent, activity, error, validation, canSave, save, requestOtp,
    setReprotect,
    setCurrent: (value: string) => { setError(null); setCurrent(value); },
    setPassword: (value: string) => { setError(null); setPassword(value); },
    setConfirmation: (value: string) => { setError(null); setConfirmation(value); },
  };
}
