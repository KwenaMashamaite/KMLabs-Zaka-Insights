import { SkeletonList } from 'kmlabs.components.reactnative';

export function LoadingSkeleton({ label, rows = 5 }: { label: string; rows?: number }) {
  return <SkeletonList accessibilityLabel={label} count={rows} />;
}
