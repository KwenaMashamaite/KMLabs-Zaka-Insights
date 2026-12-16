export interface AgentToolPermissionOperation {
  key: string;
  capability: string;
  capabilityLabel: string;
  subArea: string;
  subAreaLabel: string;
  label: string;
  allowed: boolean;
  kind: 'read' | 'create' | 'update' | 'delete';
}

export interface AgentToolPermissionsSettings {
  disabledScopes: string[];
  enabledWriteOperations: string[];
  operations: AgentToolPermissionOperation[];
}
