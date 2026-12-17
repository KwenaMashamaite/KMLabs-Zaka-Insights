import type {
  AgentCapabilityPermission, AgentOperationPermission, AgentSubAreaPermission, SaveAgentPermissionsRequest,
} from '../models/AgentToolPermissionsSettings';

export type PermissionKind = AgentOperationPermission['kind'];
type PermissionChange = SaveAgentPermissionsRequest['capabilities'][number];
type AreaChange = PermissionChange['subAreas'][number];

const accessLabels: Record<string, string> = {
  None: 'No access', ReadOnly: 'Read only', WriteOnly: 'Write only', ReadWrite: 'Read & write', Custom: 'Custom',
};

export function capabilityAccessLabel(level: string) {
  return Object.hasOwn(accessLabels, level) ? accessLabels[level] : 'Access unavailable';
}

const supports = (area: AgentSubAreaPermission, kind: PermissionKind) => kind === 'read' ? area.supportsRead : area.supportsWrite;
export const parentAllowed = (area: AgentSubAreaPermission, kind: PermissionKind) => supports(area, kind)
  && (kind === 'read' ? area.canRead : area.canWrite);

export function coarsePermission(capability: AgentCapabilityPermission, kind: PermissionKind) {
  const supported = capability.subAreas.filter((area) => supports(area, kind));
  if (!supported.length) return 'unsupported';
  return supported.every((area) => parentAllowed(area, kind)) ? 'on' : 'off';
}

export function matchesPermissions(capability: AgentCapabilityPermission, query: string) {
  const needle = query.trim().toLowerCase();
  return !needle || [
    capability.name, capability.description,
    ...capability.subAreas.flatMap((area) => [
      area.name, area.description, ...area.operations.flatMap((operation) => [operation.name, operation.description]),
    ]),
  ].some((text) => text?.toLowerCase().includes(needle));
}

export function operationStatus(area: AgentSubAreaPermission, operation: AgentOperationPermission) {
  if (!operation.isSupported) return 'Unsupported';
  if (!operation.isAllowed) return 'Denied';
  if (!parentAllowed(area, operation.kind)) return 'Disabled by ' + operation.kind + ' parent';
  return operation.isEffective ? 'Granted' : 'Not effective';
}

function areaChange(area: AgentSubAreaPermission): AreaChange {
  return { key: area.key, canRead: area.canRead, canWrite: area.canWrite, operations: [] };
}

export function parentPermissionChange(
  capability: AgentCapabilityPermission, kind: PermissionKind, allowed: boolean, areaKey?: string,
): PermissionChange | undefined {
  const subAreas = capability.subAreas
    .filter((area) => (areaKey === undefined || area.key === areaKey) && supports(area, kind) && parentAllowed(area, kind) !== allowed)
    .map((area) => ({ ...areaChange(area), [kind === 'read' ? 'canRead' : 'canWrite']: allowed }));
  return subAreas.length ? { key: capability.key, subAreas } : undefined;
}

export function operationPermissionChange(
  capability: AgentCapabilityPermission, areaKey: string, operationKey: string, allowed: boolean,
): PermissionChange | undefined {
  const area = capability.subAreas.find((entry) => entry.key === areaKey);
  const operation = area?.operations.find((entry) => entry.key === operationKey);
  if (!area || !operation?.isSupported || !parentAllowed(area, operation.kind) || operation.isAllowed === allowed) return;
  return { key: capability.key, subAreas: [{ ...areaChange(area), operations: [{ key: operationKey, isAllowed: allowed }] }] };
}
