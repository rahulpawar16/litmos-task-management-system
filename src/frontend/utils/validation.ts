// Usability-only checks; the API is the authority and its field errors are always shown.

export function required(value: string, label: string): string | undefined {
  return value.trim() ? undefined : `${label} is required.`;
}

export function maxLength(value: string, max: number, label: string): string | undefined {
  return value.length > max ? `${label} must be at most ${max} characters.` : undefined;
}

export function looksLikeEmail(value: string): string | undefined {
  return /^\S+@\S+\.\S+$/.test(value.trim()) ? undefined : "Enter a valid email address.";
}

export const PASSWORD_HINT =
  "8-128 characters with at least one upper-case letter, one lower-case letter and one digit.";
