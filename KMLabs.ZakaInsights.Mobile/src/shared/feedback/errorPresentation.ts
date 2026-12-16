import type { ControlIconName } from '../components/ControlIcon';
import { toAppError } from '../errors/errors.ts';

export function errorPresentation(reason: unknown, title?: string, retained = false, detail?: string) {
  const error = toAppError(reason);
  const heading = error.kind === 'unexpected' || error.kind === 'server' ? title ?? error.title : error.title;
  let icon: ControlIconName = 'alert';
  if (error.kind === 'offline') icon = 'wifi-off';
  if (error.kind === 'network' || error.kind === 'unavailable') icon = 'cloud-off';
  if (error.kind === 'timeout' || error.kind === 'rateLimited') icon = 'history';
  if (error.kind === 'sessionExpired' || error.kind === 'forbidden') icon = 'lock';
  if (error.kind === 'notFound') icon = 'search';
  if (error.kind === 'validation') icon = 'edit';
  if (error.kind === 'sessionRecoveredRetry') icon = 'info';
  return {
    error, heading, icon,
    message: [
      error.message,
      retained ? 'Showing the last loaded results.' : undefined,
      detail,
      error.referenceId && (error.kind === 'server' || error.kind === 'unavailable')
        ? 'Reference: ' + error.referenceId : undefined,
    ].filter(Boolean).join(' '),
  };
}
