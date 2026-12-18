import type { PetrolCardStatement } from '../models/PetrolCardStatement';

const number = new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 });
const reading = (value: unknown, units: string) => typeof value === 'number' && Number.isFinite(value) && value >= 0
  ? number.format(value) + ' ' + units : undefined;
const text = (value: unknown) => typeof value === 'string' && value.trim() ? value.trim() : undefined;

export function petrolVehicleDetails(statement: PetrolCardStatement) {
  const vehicle = statement.vehicle;
  const identity = {
    name: text(vehicle?.vehicleDescription),
    registration: text(vehicle?.registrationNumber),
    fuelType: text(vehicle?.fuelType),
    tankCapacity: reading(vehicle?.tankCapacityLitres, 'L'),
  };
  const odometer = {
    opening: reading(vehicle?.openingOdometer, 'km'),
    closing: reading(vehicle?.closingOdometer, 'km'),
    distanceTravelled: reading(vehicle?.distanceTravelledKilometres, 'km'),
  };
  const usage = {
    fuelAdded: reading(statement.usage?.litresFuelled, 'L'),
    distanceCovered: reading(statement.usage?.kilometresCovered, 'km'),
  };
  return { identity, odometer, usage, hasVehicle: [...Object.values(identity), ...Object.values(odometer)].some((value) => value !== undefined) };
}
