import type { SavingsAllocationRequest } from '../viewmodels/savingsAllocation';
import type { SavingsTarget } from '../models/SavingsTarget';
import type { TargetWrite } from '../viewmodels/monthlyTargets';
import { canCloseSavingsGoal, confirmedClosedGoal } from '../viewmodels/closeSavingsGoal';
import type { SaveSavingsGoalRequest } from '../models/SaveSavingsGoalRequest';
import type { SavingsContribution } from '../models/SavingsContribution';
import type { SavingsGoal } from '../models/SavingsGoal';
import { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { SavingsAccount } from '../models/SavingsAccount';
import type { ISavingsApiClient } from './ISavingsApiClient';

interface SavingsAccountsResponse {
  success: boolean;
  data?: SavingsAccount[] | null;
}

export class SavingsApiClient implements ISavingsApiClient {
  public constructor(private readonly http: ApiHttpClient) {}

  public async saveGoal(accountNumber: string, id: number | undefined, request: SaveSavingsGoalRequest, signal: AbortSignal): Promise<SavingsGoal> {
    const path = '/api/savings/goals' + (id === undefined ? '' : '/' + id);
    const response = await this.http.request(path, id === undefined ? 'POST' : 'PUT', id === undefined ? { ...request, accountNumber } : request, signal);
    if (!response.ok) throw new ApiHttpError('Savings goal could not be saved.', response.status);
    const body: { success?: boolean; data?: SavingsGoal } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const goal = body?.data;
    if (body?.success !== true || !goal || !Number.isInteger(goal.id) || goal.id < 1 || goal.accountNumber !== accountNumber
      || (id !== undefined && goal.id !== id) || !Array.isArray(goal.targets)) throw new Error('Savings goal update was not confirmed.');
    return goal;
  }

  public async saveTarget(goal: SavingsGoal, draft: TargetWrite, targetId: number | undefined, signal: AbortSignal): Promise<SavingsTarget> {
    if (goal.status.toLowerCase() !== 'in progress' || (targetId !== undefined && !goal.targets.some(({ id }) => id === targetId))) {
      throw new Error('The target is not editable.');
    }
    const base = { accountNumber: goal.accountNumber, name: draft.name, targetAmount: draft.targetAmount, targetDate: draft.targetDate };
    const create = targetId === undefined;
    const response = await this.http.request('/api/savings/targets' + (create ? '' : '/' + targetId), create ? 'POST' : 'PUT',
      create ? { ...base, goalId: goal.id, duplicateForRemainingMonths: draft.duplicateForRemainingMonths } : base, signal);
    if (!response.ok) throw new ApiHttpError('Savings target could not be saved.', response.status);
    const payload: { success?: boolean; data?: SavingsTarget } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const target = payload.data;
    if (payload.success !== true || !target || !Number.isSafeInteger(target.id) || target.id < 1 || target.goalId !== goal.id
      || target.accountNumber !== goal.accountNumber || (targetId !== undefined && target.id !== targetId)) {
      throw new Error('Savings target was not confirmed.');
    }
    return target;
  }

  public async removeTarget(goal: SavingsGoal, targetId: number, signal: AbortSignal): Promise<void> {
    if (goal.status.toLowerCase() !== 'in progress' || !goal.targets.some(({ id }) => id === targetId)) throw new Error('The target cannot be removed.');
    const response = await this.http.request('/api/savings/targets/' + targetId, 'DELETE', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Savings target could not be removed.', response.status);
    if (JSON.parse(response.body.replace(/^\uFEFF/, ''))?.success !== true) throw new Error('Target removal was not confirmed.');
  }

  public async commitAllocation(goal: SavingsGoal, request: SavingsAllocationRequest, signal: AbortSignal): Promise<SavingsGoal> {
    if (!Number.isInteger(goal.id) || goal.id < 1 || goal.status.toLowerCase() !== 'in progress') throw new Error('The goal is not eligible.');
    const response = await this.http.request('/api/savings/goals/' + goal.id + '/allocation-commits', 'POST', request, signal);
    if (!response.ok) throw new ApiHttpError('Savings allocation could not be confirmed.', response.status);
    const body: { success?: boolean; data?: SavingsGoal } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const data = body.data;
    if (body.success !== true || !data || data.id !== goal.id || data.accountNumber !== goal.accountNumber || !Array.isArray(data.targets)
      || !Number.isFinite(data.savedAmount) || !Number.isFinite(data.allocationBudget) || data.autoCommitAllocations !== request.autoCommitAllocations) {
      throw new Error('Savings allocation response is incomplete.');
    }
    return data;
  }

  public async closeGoal(goal: SavingsGoal, signal: AbortSignal): Promise<SavingsGoal> {
    if (!Number.isSafeInteger(goal.id) || goal.id < 1 || !canCloseSavingsGoal(goal)) throw new Error('The savings goal cannot be closed.');
    const response = await this.http.request('/api/savings/goals/' + goal.id + '/close', 'POST', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Savings goal could not be closed.', response.status);
    const payload: { success?: boolean; data?: SavingsGoal } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload.success !== true || !confirmedClosedGoal(goal, payload.data)) throw new Error('Goal closure was not confirmed.');
    return payload.data;
  }

  public async getGoals(signal: AbortSignal): Promise<SavingsGoal[]> {
    const reply = await this.http.request('/api/savings/goals', 'GET', undefined, signal);
    if (!reply.ok) throw new ApiHttpError('Savings goals could not be loaded.', reply.status);
    try {
      const envelope = JSON.parse(reply.body.replace(/^\uFEFF/, '').trim());
      if (!envelope?.success || !Array.isArray(envelope.data) || envelope.data.some((goal: SavingsGoal) =>
        !goal || !Number.isSafeInteger(goal.id) || !Array.isArray(goal.targets) || typeof goal.accountNumber !== 'string' ||
        typeof goal.accountName !== 'string' || typeof goal.name !== 'string' || typeof goal.status !== 'string' ||
        !Number.isFinite(goal.savedAmount) || !Number.isFinite(goal.targetAmount))) throw new Error('Invalid savings goals.');
      return envelope.data as SavingsGoal[];
    } catch {
      throw new ApiHttpError('Savings goals could not be loaded.', reply.status);
    }
  }

  public async getContributions(signal: AbortSignal): Promise<SavingsContribution[]> {
    const response = await this.http.request('/api/savings/contributions', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Savings contributions could not be loaded.', response.status);
    const payload: { success?: boolean; data?: SavingsContribution[] } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || !Array.isArray(payload.data) || payload.data.some((row) =>
      !row || typeof row.accountNumber !== 'string' || !row.accountNumber || typeof row.accountName !== 'string'
      || typeof row.date !== 'string' || !Number.isFinite(Date.parse(row.date)) || !Number.isFinite(row.amount)
      || row.amount <= 0 || !Number.isSafeInteger(Math.round(row.amount * 100)))) {
      throw new ApiHttpError('Savings contributions were not returned by the API.', response.status);
    }
    return payload.data;
  }

  public async getAccounts(signal: AbortSignal): Promise<SavingsAccount[]> {
    const response = await this.http.request('/api/savings/accounts', 'GET', undefined, signal);
    if (!response.ok) {
      throw new ApiHttpError('Savings could not be loaded.', response.status);
    }

    let payload: SavingsAccountsResponse;
    try {
      payload = JSON.parse(response.body.replace(/^\uFEFF/, '').trim()) as SavingsAccountsResponse;
    } catch {
      throw new ApiHttpError('Invalid savings response.', response.status);
    }

    if (!payload || typeof payload !== 'object' || !payload.success || !Array.isArray(payload.data) ||
      payload.data.some((account) => !account || typeof account.provider !== 'string' ||
        !account.provider || typeof account.accountNumber !== 'string' || !account.accountNumber ||
        !Number.isFinite(account.currentBalance) ||
        !Number.isSafeInteger(Math.round(account.currentBalance * 100)))) {
      throw new ApiHttpError('Savings accounts were not returned by the API.', response.status);
    }

    const keys = payload.data.map((account) => JSON.stringify([account.provider, account.accountNumber]));
    if (new Set(keys).size !== keys.length) {
      throw new ApiHttpError('Duplicate savings accounts were returned.', response.status);
    }

    return payload.data;
  }
}
