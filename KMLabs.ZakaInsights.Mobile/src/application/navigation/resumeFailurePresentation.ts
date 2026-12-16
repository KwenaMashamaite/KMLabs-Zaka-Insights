interface ErrorIncident { kind: string }

/** Presentation is separate from the underlying failure, which the renewal controller still owns. */
export function shouldShowResumeFailure(error: ErrorIncident | undefined, dismissed: ErrorIncident | undefined, retrying: boolean) {
  return Boolean(error && error !== dismissed && !retrying &&
    error.kind !== 'cancelled' && error.kind !== 'sessionExpired');
}
