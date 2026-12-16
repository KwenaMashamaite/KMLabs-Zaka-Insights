import type { PetrolCardStatement } from '../models/PetrolCardStatement';

const reading = (value: unknown, units: string) => typeof value === 'number' && Number.isFinite(value) && value >= 0
  ? new Intl.NumberFormat('en-ZA', { maximumFractionDigits: 2 }).format(value) + ' ' + units : undefined;
const text = (value: unknown) => typeof value === 'string' && value.trim() ? value.trim() : undefined;

export function petrolVehicleDetails(statement: PetrolCardStatement) {
  const vehicle = statement.vehicle;
  const details = [
    { label: 'Registration', value: text(vehicle?.registrationNumber) },
    { label: 'Opening odometer', value: reading(vehicle?.openingOdometer, 'km') },
    { label: 'Closing odometer', value: reading(vehicle?.closingOdometer, 'km') },
    { label: 'Distance travelled', value: reading(vehicle?.distanceTravelledKilometres, 'km') },
    { label: 'Tank capacity', value: reading(vehicle?.tankCapacityLitres, 'L') },
    { label: 'Fuel type', value: text(vehicle?.fuelType) },
  ];
  const usage = [
    { label: 'Litres fuelled', value: reading(statement.usage?.litresFuelled, 'L') },
    { label: 'Kilometres covered', value: reading(statement.usage?.kilometresCovered, 'km') },
  ];
  return { name: text(vehicle?.vehicleDescription), details, usage, hasVehicle: !!(text(vehicle?.vehicleDescription) || details.some(({ value }) => value !== undefined)) };
}
