export function homeProfileIdentity(name: string, surname: string): { initials: string; label: string } {
  const given = name.trim();
  const family = surname.trim();
  const words = given.split(/\s+/).filter(Boolean);
  const initial = (value: string) => Array.from(value)[0]?.toLocaleUpperCase() ?? '';
  const initials = family
    ? initial(words[0] ?? '') + initial(family)
    : initial(words[0] ?? '') + (words.length > 1 ? initial(words[words.length - 1]) : '');
  const fullName = [given, family].filter(Boolean).join(' ');
  return { initials, label: fullName ? 'Open profile for ' + fullName : 'Open profile' };
}
