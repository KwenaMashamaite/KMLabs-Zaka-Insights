const providers = {
  capitec: { label: 'Capitec Bank', logo: 'capitec' },
  discovery: { label: 'Discovery Bank', logo: 'discovery' },
  standardbank: { label: 'Standard Bank', logo: 'standardbank' },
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
    case 'volkswagen-financial-services':
    case 'volkswagen financial services':
      return { label: 'Volkswagen Financial Services', logo: null };
    default:
      return { label: label || 'Bank not specified', logo: null };
  }
}
