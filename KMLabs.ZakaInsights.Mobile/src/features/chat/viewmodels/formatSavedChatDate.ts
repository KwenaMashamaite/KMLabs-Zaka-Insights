const locale = 'en-ZA';

export function formatSavedChatDate(value: string, now = new Date()) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return '';
  const yesterday = new Date(now);
  yesterday.setDate(now.getDate() - 1);
  const day = date.toDateString();
  const relative = day === now.toDateString() ? 'Today' : day === yesterday.toDateString() ? 'Yesterday' : undefined;
  return relative ? relative + ', ' + date.toLocaleTimeString(locale, { hour: '2-digit', minute: '2-digit', hour12: false })
    : date.toLocaleDateString(locale, { day: 'numeric', month: 'short', year: 'numeric' });
}
