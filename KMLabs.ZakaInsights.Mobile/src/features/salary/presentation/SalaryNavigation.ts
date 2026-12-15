import { PaySlip } from '../models/SalaryApiTypes';

export type SalaryStackParamList = {
  History: undefined;
  Benefits: undefined;
  Increase: undefined;
  Annual: undefined;
  PayslipDetails: { paySlip: PaySlip };
  PayslipDocument: { paySlip: PaySlip };
  Payslips: undefined;
};
