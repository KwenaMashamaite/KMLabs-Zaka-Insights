import type { MoreDestinationId } from '../models/MoreMenuOption';
import type { MoreStackParamList } from './MoreNavigation';

const destinationRoutes: Record<MoreDestinationId, keyof MoreStackParamList> = {
  salary: 'Salary',
  uploads: 'Uploads',
  insights: 'Insights',
};

interface TabRoute {
  name: string;
  params?: object;
  state?: { index?: number; routes: readonly { name: string }[] };
}

export function getActiveMoreDestination(state: { index: number; routes: readonly TabRoute[] }): MoreDestinationId | undefined {
  const tab = state.routes[state.index];
  if (tab?.name !== 'More') {
    return undefined;
  }

  const nested = tab.state?.routes[tab.state.index ?? 0]?.name;
  const requested = tab.params && 'screen' in tab.params ? tab.params.screen : undefined;
  const name = nested ?? requested ?? 'Uploads';

  if (name === 'Salary') {
    return 'salary';
  }

  if (name === 'Insights') return 'insights';

  if (name === 'Uploads') {
    return 'uploads';
  }

  return undefined;
}

export function getMoreDestinationRoute(destination: MoreDestinationId): keyof MoreStackParamList {
  return destinationRoutes[destination];
}
