import assert from 'node:assert/strict';
import test from 'node:test';
import { petrolVehicleDetails } from '../src/features/benefits/viewmodels/petrolVehicle.ts';

test('vehicle details keep source values and never infer absent vehicle data from readings', () => {
  assert.equal(petrolVehicleDetails({ usage: { litresFuelled: 50 } }).hasVehicle, false);
  const vehicle = petrolVehicleDetails({ vehicle: { vehicleDescription: 'Test vehicle', openingOdometer: 0, fuelType: 'Petrol' }, usage: { litresFuelled: 30 } });
  assert.equal(vehicle.details.find(({ label }) => label === 'Opening odometer').value, '0 km');
  assert.equal(vehicle.details.find(({ label }) => label === 'Closing odometer').value, undefined);
  assert.equal(vehicle.usage[0].value, '30 L');
});
