import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { LibraryDocument } from '../models/LibraryDocument';
import { confirmedReportEmailQueue, selectedBudgetEmailPath } from '../viewmodels/budgetReportEmail';

const unavailable = 'Document email delivery is currently unavailable. Please try again later.';
const noBudget = 'There is no active budget available to report on.';
const interimDisabled = 'Enable interim budget reports in Settings before requesting a progress report.';

export class BudgetReportEmailError extends Error {}

export class BudgetReportEmailClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async allowed(current: boolean, signal: AbortSignal): Promise<boolean> {
    const flags = await this.http.request('/api/features', 'GET', undefined, signal);
    if (!flags.ok) throw new ApiHttpError('Couldn’t check email availability.', flags.status);
    const flagPayload: { success?: boolean; data?: { name?: string; enabled?: boolean }[] } = JSON.parse(flags.body.replace(/^\uFEFF/, ''));
    if (flagPayload.success !== true || !Array.isArray(flagPayload.data)) throw new Error('Email capability was not returned.');
    if (!flagPayload.data.some((flag) => flag?.name === 'OnDemandDocumentEmails' && flag.enabled === true)) return false;
    if (!current) return true;
    const financial = await this.http.request('/api/settings/financial', 'GET', undefined, signal);
    if (!financial.ok) throw new ApiHttpError('Couldn’t check budget report preferences.', financial.status);
    const settings: { success?: boolean; data?: { interimBudgetReportsEnabled?: boolean } } = JSON.parse(financial.body.replace(/^\uFEFF/, ''));
    if (settings.success !== true || typeof settings.data?.interimBudgetReportsEnabled !== 'boolean') throw new Error('Interim report preferences were not returned.');
    return settings.data.interimBudgetReportsEnabled;
  }

  public async queue(document: LibraryDocument | undefined, signal: AbortSignal): Promise<void> {
    const path = document ? selectedBudgetEmailPath(document) : '/api/documents/budget/current/email';
    if (!path || !(await this.allowed(!document, signal))) throw new BudgetReportEmailError('This email option is no longer available.');
    const response = await this.http.request(path, 'POST', undefined, signal);
    if (confirmedReportEmailQueue(response.status, response.body)) return;
    if (response.status === 404) throw new BudgetReportEmailError('This report is no longer available. Refresh the document list.');
    if (response.status === 400) {
      let message: unknown;
      try { message = JSON.parse(response.body.replace(/^\uFEFF/, '')).message; } catch { /* Unrecognised response. */ }
      if (message === unavailable || message === noBudget || message === interimDisabled) throw new BudgetReportEmailError(message);
    }
    throw new ApiHttpError('Could not confirm that report email was queued.', response.status);
  }
}
