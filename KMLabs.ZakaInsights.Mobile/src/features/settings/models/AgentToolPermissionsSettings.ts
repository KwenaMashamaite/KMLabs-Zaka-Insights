export interface AgentToolPermissionOperation {
  key: string;
  capability: string;
  capabilityLabel: string;
  subArea: string;
  subAreaLabel: string;
  label: string;
  allowed: boolean;
}

export interface AgentToolPermissionsSettings {
  disabledScopes: string[];
  operations: AgentToolPermissionOperation[];
}
