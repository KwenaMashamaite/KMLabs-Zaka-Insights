import { createContext, useContext, useEffect, useRef, type ComponentProps, type ReactNode } from 'react';
import { SettingsSection, type IconName, type InformationDocument } from 'kmlabs.components.reactnative';
import { Screen } from '../../../shared/components/Screen';
import { ScreenHeader } from '../../../shared/components/ScreenHeader';

export const SettingsPanelContext = createContext<{ register: (refresh: () => Promise<unknown>) => () => void; setBlocked: (busy: boolean) => void } | null>(null);

export function SettingsPanelFrame({ title, description, icon, information, status, blocked, onBack, footer, refresh, refreshControl, children, belowSection }: {
  title: string; description: string; icon: IconName; information?: InformationDocument; status?: string; blocked?: boolean;
  onBack?: () => void; footer?: ReactNode; refresh?: () => Promise<unknown>;
  refreshControl?: ComponentProps<typeof Screen>['refreshControl']; children: ReactNode; belowSection?: ReactNode;
}) {
  const context = useContext(SettingsPanelContext);
  const latest = useRef(refresh);
  latest.current = refresh;
  const canRefresh = !!refresh;
  useEffect(() => {
    if (canRefresh) return context?.register(() => latest.current?.() ?? Promise.resolve());
  }, [context, canRefresh]);
  useEffect(() => {
    if (!blocked || !context) return;
    context.setBlocked(true);
    return () => context.setBlocked(false);
  }, [blocked, context]);
  const section = <SettingsSection title={title} description={description} icon={icon} information={information} status={status}>
    {children}
    {footer}
  </SettingsSection>;
  const content = <>{section}{belowSection}</>;
  if (context) return content;
  return <Screen header={<ScreenHeader eyebrow="Settings" title={title} description={description} onBack={onBack} />} refreshControl={refreshControl}>
    {content}
  </Screen>;
}
