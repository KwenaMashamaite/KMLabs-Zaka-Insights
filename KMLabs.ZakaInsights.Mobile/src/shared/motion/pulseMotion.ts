export const pulseMotion = {
  minimumOpacity: 0.35,
  maximumOpacity: 0.8,
  reducedOpacity: 0.65,
  halfDuration: 800,
} as const;

export function pulseCurve(progress: number): number {
  return (1 - Math.cos(2 * Math.PI * progress)) / 2;
}