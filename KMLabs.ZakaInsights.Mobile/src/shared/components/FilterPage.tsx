import type { ReactNode } from 'react';
import { useFocusedBack } from '../navigation/useFocusedBack';
import { Screen } from './Screen';
import { ScreenHeader } from './ScreenHeader';

interface FilterPageProps {
  title: string;
  onBack: () => void;
  footer: ReactNode;
  children: ReactNode;
}

export function FilterPage({ title, onBack, footer, children }: FilterPageProps) {
  useFocusedBack(onBack);

  return (
    <Screen backdrop="home" header={<ScreenHeader title={title}
      description="Choose what to include, then apply your filters." onBack={onBack} />} footer={footer}>
      {children}
    </Screen>
  );
}
