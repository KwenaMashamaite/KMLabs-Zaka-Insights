export interface UploadLease {
  start(): void;
  stop(): void;
}

/** Scope foreground service to the batch, including gaps between individual HTTP requests. */
export async function withUploadLease<T>(
  lease: UploadLease | null,
  signal: AbortSignal,
  operation: (signal: AbortSignal) => Promise<T>,
): Promise<T> {
  if (signal.aborted) throw new DOMException('Cancelled', 'AbortError');
  lease?.start();
  let released = false;
  const release = () => {
    if (released) return;
    released = true;
    // Cleanup cannot convert a confirmed import into a failed import.
    try { lease?.stop(); } catch { /* OS may already have removed the service. */ }
  };
  signal.addEventListener('abort', release, { once: true });
  try {
    if (signal.aborted) throw new DOMException('Cancelled', 'AbortError');
    return await operation(signal);
  } finally {
    signal.removeEventListener('abort', release);
    release();
  }
}
