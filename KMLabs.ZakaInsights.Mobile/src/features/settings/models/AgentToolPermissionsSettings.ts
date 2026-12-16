export interface AgentOperationPermission {
  key: string;
  name: string;
  description: string;
  kind: 'read' | 'write';
  isSupported: boolean;
  isAllowed: boolean;
  isConfigured: boolean;
  isEffective: boolean;
}

export interface AgentSubAreaPermission {
  key: string;
  name: string;
  description: string;
  supportsRead: boolean;
  supportsWrite: boolean;
  canRead: boolean;
  canWrite: boolean;
  operations: AgentOperationPermission[];
}

export interface AgentCapabilityPermission {
  key: string;
  name: string;
  description: string;
  accessLevel: string;
  subAreas: AgentSubAreaPermission[];
}

export interface AgentToolPermissionsSettings {
  capabilities: AgentCapabilityPermission[];
}

export interface SaveAgentPermissionsRequest {
  capabilities: { key: string; subAreas: {
    key: string; canRead: boolean; canWrite: boolean; operations: { key: string; isAllowed: boolean }[];
  }[] }[];
}
