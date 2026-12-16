export function documentPdfPath(identity: { id: string; isStored: boolean }): string | undefined {
  if (identity.isStored) {
    if (!/^[1-9]\d*$/.test(identity.id) || !Number.isSafeInteger(Number(identity.id)) || Number(identity.id) > 2147483647) return;
    return '/api/documents/stored/' + identity.id;
  }
  if (!/^[A-Za-z0-9][A-Za-z0-9_-]{0,159}$/.test(identity.id)) return;
  return '/api/documents/' + encodeURIComponent(identity.id);
}

export function isDocumentPdf(bytes: ArrayBuffer): boolean {
  const data = new Uint8Array(bytes);
  return [37, 80, 68, 70, 45].every((byte, index) => data[index] === byte);
}

export function pdfExportName(name?: string): string {
  const base = name?.split(/[\\/]/).pop()?.replace(/[\u0000-\u001f\u007f]/g, '').trim();
  if (!base || base === '.' || base === '..') return 'ZakaInsights.pdf';
  const stem = base.replace(/\.pdf$/i, '').slice(0, 180);
  return (stem || 'ZakaInsights') + (base.match(/\.pdf$/i)?.[0] ?? '.pdf');
}
