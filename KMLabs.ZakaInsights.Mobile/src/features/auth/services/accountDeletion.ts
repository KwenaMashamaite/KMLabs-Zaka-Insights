export function confirmedAccountDeletion(body: string): boolean {
  try {
    const payload: { success?: unknown } = JSON.parse(body.replace(/^\uFEFF/, ''));
    return payload?.success === true;
  } catch {
    return false;
  }
}
