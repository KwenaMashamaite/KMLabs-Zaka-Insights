import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import {
  capabilityAccessLabel, coarsePermission, matchesPermissions, operationPermissionChange,
  operationStatus, parentPermissionChange,
} from '../src/features/settings/viewmodels/agentPermissionPresentation.ts';

const read = (path) => readFileSync(new URL('../src/features/settings/presentation/' + path, import.meta.url), 'utf8');
const operation = {
  key: 'rename', name: 'Rename account', description: 'Change a display name', kind: 'write',
  isSupported: true, isAllowed: false, isConfigured: true, isEffective: false,
};
const area = {
  key: 'details', name: 'Account details', description: 'Find balances',
  supportsRead: true, supportsWrite: true, canRead: false, canWrite: true, operations: [operation],
};
const other = {
  ...area, key: 'history', name: 'Balance history', supportsWrite: false, canWrite: false, canRead: true, operations: [],
};
const capability = { key: 'accounts', name: 'Accounts', description: 'Bank accounts', accessLevel: 'Custom', subAreas: [area, other] };

test('search matches capability, sub-area or operation text, without matching unrelated capabilities', () => {
  for (const query of ['ACCOUNTS', ' balance history ', 'display name', 'rename account', '']) {
    assert.equal(matchesPermissions(capability, query), true);
  }
  assert.equal(matchesPermissions(capability, 'budget report'), false);
});

test('capability toggles reflect supported sub-areas and cannot overwrite individual settings', () => {
  assert.equal(coarsePermission(capability, 'read'), 'off');
  assert.equal(coarsePermission(capability, 'write'), 'on');
  assert.equal(coarsePermission({ ...capability, subAreas: [other] }, 'write'), 'unsupported');
  assert.equal(capabilityAccessLabel(capability.accessLevel), 'Custom');
  assert.deepEqual(parentPermissionChange(capability, 'read', true), {
    key: 'accounts', subAreas: [{ key: 'details', canRead: true, canWrite: true, operations: [] }],
  });
  assert.deepEqual(parentPermissionChange(capability, 'write', false), {
    key: 'accounts', subAreas: [{ key: 'details', canRead: false, canWrite: false, operations: [] }],
  });
  assert.equal(parentPermissionChange(capability, 'write', true, 'history'), undefined);
  assert.equal(operation.isAllowed, false);
});

test('operation edits retain the current parents and cannot bypass a disabled parent or unsupported operation', () => {
  assert.deepEqual(operationPermissionChange(capability, 'details', 'rename', true), {
    key: 'accounts', subAreas: [{ key: 'details', canRead: false, canWrite: true, operations: [{ key: 'rename', isAllowed: true }] }],
  });
  assert.equal(operationPermissionChange({ ...capability, subAreas: [{ ...area, canWrite: false }] }, 'details', 'rename', true), undefined);
  assert.equal(operationPermissionChange({ ...capability, subAreas: [{ ...area, operations: [{ ...operation, isSupported: false }] }] },
    'details', 'rename', true), undefined);
  assert.equal(operationStatus(area, operation), 'Denied');
  assert.equal(operationStatus({ ...area, canWrite: false }, { ...operation, isAllowed: true }), 'Disabled by write parent');
  assert.equal(operationStatus(area, { ...operation, isAllowed: true, isEffective: true }), 'Granted');
});

test('capability cards are siblings of the search section, with individual controls behind Configure', () => {
  const view = read('AgentToolPermissionsView.tsx');
  const card = read('PermissionCapabilityCard.tsx');
  const sheet = read('PermissionConfigurationSheet.tsx');
  assert.match(view, /<SearchField placeholder="Search permissions"/);
  assert.match(view, /belowSection=\{[\s\S]+<PermissionCapabilityCard/);
  assert.match(view, /<PermissionConfigurationSheet key=\{configured.key\}/);
  assert.match(card, /<Pill label=\{capabilityAccessLabel\(capability.accessLevel\)\}/);
  assert.match(card, /label="Configure sub-areas"/);
  assert.match(sheet, /<BottomSheet visible[^\n]+dismissible=\{!saving\}/);
  assert.match(sheet, /<LabelledToggle label="Read"/);
  assert.match(sheet, /<LabelledToggle label="Write"/);
  assert.match(sheet, /expanded === area.key \? <View/);
});
