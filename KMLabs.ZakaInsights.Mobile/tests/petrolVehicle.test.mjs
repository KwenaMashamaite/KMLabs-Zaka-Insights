import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import ts from 'typescript';
import { getAppColors } from '../src/theme/appTheme.ts';
import { petrolVehicleDetails } from '../src/features/benefits/viewmodels/petrolVehicle.ts';

const statement = {
  vehicle: {
    vehicleDescription: ' Example hatchback ', registrationNumber: ' TEST123 ', fuelType: 'Petrol',
    tankCapacityLitres: 45, openingOdometer: 1000, closingOdometer: 1350, distanceTravelledKilometres: 325,
  },
  usage: { litresFuelled: 20.5, kilometresCovered: 810 },
};

test('vehicle and statement distances are distinct reported values, not calculated from odometer readings', () => {
  const model = petrolVehicleDetails(statement);
  assert.deepEqual(model.identity, { name: 'Example hatchback', registration: 'TEST123', fuelType: 'Petrol', tankCapacity: '45 L' });
  assert.equal(model.odometer.distanceTravelled, '325 km');
  assert.equal(model.usage.distanceCovered, '810 km');
  assert.equal(petrolVehicleDetails({ vehicle: { openingOdometer: 25, closingOdometer: 100 } }).odometer.distanceTravelled, undefined);
});

test('zero readings remain valid and missing, invalid or negative values are unavailable', () => {
  const vehicle = petrolVehicleDetails({ vehicle: { openingOdometer: 0, closingOdometer: -1, tankCapacityLitres: NaN }, usage: { litresFuelled: 0 } });
  assert.equal(vehicle.hasVehicle, true);
  assert.equal(vehicle.odometer.opening, '0 km');
  assert.equal(vehicle.odometer.closing, undefined);
  assert.equal(vehicle.identity.tankCapacity, undefined);
  assert.equal(vehicle.usage.fuelAdded, '0 L');
  assert.equal(petrolVehicleDetails({ usage: { litresFuelled: 50 } }).hasVehicle, false);
});

const jsx = (type, props) => ({ type, props });
const find = (node, type) => Array.isArray(node) ? node.flatMap((child) => find(child, type))
  : !node?.props ? [] : [...(node.type === type ? [node.props] : []), ...find(node.props.children, type)];

const js = ts.transpileModule(readFileSync(new URL('../src/features/benefits/presentation/PetrolVehiclePanel.tsx', import.meta.url), 'utf8'), {
  compilerOptions: { module: ts.ModuleKind.CommonJS, jsx: ts.JsxEmit.ReactJSX },
}).outputText;

function render(data, mode, width, fontScale = 1) {
  const modules = {
    'react/jsx-runtime': { jsx, jsxs: jsx },
    'react-native': { View: 'View', Text: 'Text', useWindowDimensions: () => ({ width, fontScale }),
      StyleSheet: { create: (styles) => styles, hairlineWidth: 1 } },
    'kmlabs.components.reactnative': { Icon: 'Icon' },
    AppThemeProvider: { useAppTheme: () => ({ colors: getAppColors(mode) }) },
    layoutTokens: { spacing: {}, typography: {}, radius: {} },
    petrolVehicle: { petrolVehicleDetails },
  };
  const exports = {};
  new Function('require', 'exports', js)((path) => {
    const key = path.split('/').at(-1);
    return modules[path] ?? modules[key] ?? { [key]: key };
  }, exports);
  return exports.PetrolVehiclePanel({ statement: data });
}

for (const mode of ['light', 'dark']) {
  test(mode + ': Vehicle tab separates identity, odometer and statement usage', () => {
    const tree = render(statement, mode, 380);
    const [identity, odometer, fuelAdded, distanceCovered] = find(tree, 'Panel');
    assert.equal(find(identity.children, 'AppArtwork')[0].name, 'vehicle');
    assert.deepEqual(find(identity.children, 'Text').map(({ children }) => children),
      ['Example hatchback', 'Registration', 'TEST123', 'Fuel type', 'Petrol', 'Tank capacity', '45 L']);
    assert.equal(find(odometer.children, 'Icon')[0].name, 'arrowRight');
    assert.ok(find(odometer.children, 'Text').some(({ children }) => children === '325 km'));
    assert.deepEqual(find(fuelAdded.children, 'Text').map(({ children }) => children), ['Fuel added', petrolVehicleDetails(statement).usage.fuelAdded]);
    assert.deepEqual(find(distanceCovered.children, 'Text').map(({ children }) => children), ['Distance covered', '810 km']);
  });
}

test('narrow or large-text layouts stack without losing any readings', () => {
  for (const [width, fontScale] of [[300, 1], [380, 1.5]]) {
    const tree = render(statement, 'light', width, fontScale);
    assert.equal(find(tree, 'Icon').length, 0);
    assert.equal(find(tree, 'Panel').length, 4);
    const texts = find(tree, 'Text').map(({ children }) => children);
    assert.ok(texts.includes('45 L') && texts.includes('325 km') && texts.includes('810 km'));
  }
});

test('a missing vehicle still shows statement usage independently', () => {
  const tree = render({ usage: { litresFuelled: 0 } }, 'dark', 380);
  assert.equal(find(tree, 'FeedbackNotice')[0].title, 'Vehicle details unavailable');
  assert.deepEqual(find(tree, 'Text').map(({ children }) => children), ['Statement usage', 'Fuel added', '0 L', 'Distance covered', 'Unavailable']);
});
