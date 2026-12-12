/** Case-insensitive lookup so `title` and `Title` keys both map to the form field. */
export function fieldError(
  errors: Record<string, string[]> | undefined,
  field: string,
): string | undefined {
  if (!errors) return undefined;
  const key = Object.keys(errors).find((k) => k.toLowerCase() === field.toLowerCase());
  return key ? errors[key]?.join(" ") : undefined;
}
