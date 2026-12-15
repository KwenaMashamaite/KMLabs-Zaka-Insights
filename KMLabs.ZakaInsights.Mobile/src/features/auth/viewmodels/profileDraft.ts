import type { UpdateProfileRequest } from '../models/UpdateProfileRequest';

/** Only editable name fields are accepted for profile updates. */
export function profileUpdate(draft: UpdateProfileRequest): UpdateProfileRequest | undefined {
  const name = draft.name.trim();
  const surname = draft.surname.trim();
  return name && surname ? { name, surname } : undefined;
}
