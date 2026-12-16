const providers = {
  capitec: { label: 'Capitec Bank', monogram: 'C', color: '#005B76' },
  discovery: { label: 'Discovery Bank', monogram: 'D', color: '#17584E' },
  standardbank: { label: 'Standard Bank', monogram: 'SB', color: '#003B79' },
} as const;

export function bankProviderPresentation(provider: string | null | undefined) {
  const label = provider?.trim() || '';
  switch (label.toLowerCase()) {
    case 'capitec':
    case 'capitec bank':
      return providers.capitec;
    case 'discovery':
    case 'discovery bank':
      return providers.discovery;
    case 'standardbank':
    case 'standard bank':
      return providers.standardbank;
    default:
      return { label: label || 'Bank not specified', monogram: null, color: null };
  }
}
