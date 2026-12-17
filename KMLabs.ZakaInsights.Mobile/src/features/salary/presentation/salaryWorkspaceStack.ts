import { workspaceStack } from '../../../application/navigation/workspaceStack';
import type { SalaryStackParamList } from './SalaryNavigation';

const detailRoots: Partial<Record<keyof SalaryStackParamList, keyof SalaryStackParamList>> = {
  PetrolStatement: 'Benefits',
  PetrolStatementPdf: 'Benefits',
  PayslipDetails: 'Payslips',
  PayslipDocument: 'Payslips',
};

export const salaryWorkspaceStack = workspaceStack<SalaryStackParamList>((name) => detailRoots[name] ?? name);
