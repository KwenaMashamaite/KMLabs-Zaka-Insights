import { PaySlip } from '../models/SalaryApiTypes';

export type SalaryStackParamList = {
  History: undefined;
  PayslipDetails: { paySlip: PaySlip };
  PayslipDocument: { paySlip: PaySlip };
  Payslips: undefined;
};
