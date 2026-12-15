import type { PaySlip } from './PaySlip';

export type PayslipIdentity = Pick<PaySlip, 'id' | 'provider' | 'salaryMonth'>;
