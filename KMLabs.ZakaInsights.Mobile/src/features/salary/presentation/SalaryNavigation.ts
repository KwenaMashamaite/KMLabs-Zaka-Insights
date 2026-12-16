import type { PetrolStatementIdentity } from '../../benefits/models/PetrolStatementIdentity';
import { PaySlip } from '../models/SalaryApiTypes';

export type SalaryStackParamList = {
  History: undefined;
  Benefits: undefined;
  PetrolStatementPdf: PetrolStatementIdentity;
  PetrolStatement: PetrolStatementIdentity;
  Increase: undefined;
  Annual: undefined;
  PayslipDetails: { paySlip: PaySlip };
  PayslipDocument: { paySlip: PaySlip };
  Payslips: undefined;
};
