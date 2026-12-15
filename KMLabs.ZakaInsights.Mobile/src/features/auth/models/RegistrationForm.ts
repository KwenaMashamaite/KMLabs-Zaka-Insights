export interface RegistrationFormValues {
  name: string;
  surname: string;
  email: string;
  password: string;
  confirmPassword: string;
}

export type RegistrationField = keyof RegistrationFormValues;


export type RegistrationErrors = Partial<Record<RegistrationField, string>>;
