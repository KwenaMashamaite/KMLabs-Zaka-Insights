import type { WorkspacePosition } from './WorkspacePosition';
import type { NavigationState } from '@react-navigation/native';
import type { SessionEndReason } from '../../features/auth/services/sessionInactivity';

/** Retains navigation in memory only between an inactivity lock and the next successful sign-in. */
export class InactivityNavigation {
  private saved?: { accountId: string; state: NavigationState; workspace?: WorkspacePosition };

  public capture(reason: SessionEndReason, accountId: string, state: NavigationState | undefined, workspace?: WorkspacePosition): void {
    this.saved = reason === 'inactivity' && state?.routes[state.index]?.name === 'Main'
      ? { accountId, state, workspace: workspace?.snapshot(state) }
      : undefined;
  }

  public forAccount(accountId: string | undefined): NavigationState | undefined {
    const saved = this.saved;
    return saved && saved.accountId === accountId ? saved.state : undefined;
  }

  public workspaceForAccount(accountId: string | undefined): WorkspacePosition | undefined {
    const saved = this.saved;
    return saved && saved.accountId === accountId ? saved.workspace : undefined;
  }

  public clear(): void { this.saved = undefined; }
}
