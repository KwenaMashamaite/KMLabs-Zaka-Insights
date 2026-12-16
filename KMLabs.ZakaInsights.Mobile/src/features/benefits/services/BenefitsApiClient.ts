import type { ApiHttpClient } from '../../../shared/http/ApiHttpClient';
import { ApiHttpError } from '../../../shared/http/ApiHttpError';
import type { PetrolCardBenefit } from '../models/PetrolCardBenefit';

export class BenefitsApiClient {
  public constructor(private readonly http: Pick<ApiHttpClient, 'request'>) {}

  public async updateCompanyLimit(provider: string, cardId: number, companyLimit: number, signal: AbortSignal): Promise<number> {
    if (!provider.trim() || !Number.isSafeInteger(cardId) || cardId < 1 || !Number.isFinite(companyLimit)
      || companyLimit < 0 || !Number.isSafeInteger(Math.round(companyLimit * 100))) throw new Error('Invalid company limit.');
    const response = await this.http.request('/api/benefits/petrol-card/' + encodeURIComponent(provider) + '/' + cardId + '/limit',
      'PUT', { companyLimit }, signal);
    if (!response.ok) throw new ApiHttpError('Could not save the company limit.', response.status);
    const payload: { success?: boolean; data?: { provider?: string; petrolCardId?: number; companyLimit?: number } } =
      JSON.parse(response.body.replace(/^\uFEFF/, ''));
    const result = payload.data;
    if (payload.success !== true || result?.provider?.toLowerCase() !== provider.toLowerCase()
      || result?.petrolCardId !== cardId || result.companyLimit !== companyLimit) throw new Error('The updated company limit was not confirmed.');
    return result.companyLimit;
  }

  /** Get petrol-card statements available to the current account. */
  public async getPetrolCards(signal: AbortSignal): Promise<PetrolCardBenefit[]> {
    const response = await this.http.request('/api/benefits/petrol-card', 'GET', undefined, signal);
    if (!response.ok) throw new ApiHttpError('Petrol-card statements could not be loaded.', response.status);
    const payload: { success?: boolean; data?: PetrolCardBenefit[] } = JSON.parse(response.body.replace(/^\uFEFF/, ''));
    if (payload?.success !== true || !Array.isArray(payload.data)
      || payload.data.some((card) => !card || !Number.isInteger(card.id) || typeof card.provider !== 'string'
        || !card.provider.trim() || !Array.isArray(card.statements) || card.statements.some((statement) =>
          !statement || !Number.isInteger(statement.id) || typeof statement.statementMonth !== 'string'
          || !Number.isFinite(Date.parse(statement.statementMonth)) || typeof statement.companyName !== 'string'
          || !Number.isFinite(statement.totalAmount) || (statement.transactions !== undefined
            && (!Array.isArray(statement.transactions) || statement.transactions.some((tx) => !tx || !Number.isInteger(tx.id)
              || typeof tx.transactionDate !== 'string' || !Number.isFinite(Date.parse(tx.transactionDate))
              || typeof tx.description !== 'string' || !Number.isFinite(tx.totalAmount))))))) {
      throw new Error('The petrol-card statement response is incomplete.');
    }
    return payload.data;
  }
}
