import type { LibraryDocument, LibraryDocumentGroup } from '../models/LibraryDocument';
import { bankProviderPresentation } from '../../../shared/components/bankProviderPresentation';

const months = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December'];

export function libraryDocumentGroup(document: LibraryDocument): LibraryDocumentGroup | undefined {
  switch (String(document.kind).toLowerCase()) {
    case '1': case 'budget': return !document.isStored ? 'budgets' : undefined;
    case '2': case 'payslip': return document.isStored ? 'payslips' : undefined;
    case '3': case 'statement': return document.isStored ? 'statements' : undefined;
    case '4': case 'carfinancestatement': return document.isStored ? 'carFinance' : undefined;
    default: return undefined;
  }
}

function dateParts(value?: string) {
  const match = /^(\d{4})-(0[1-9]|1[0-2])-(0[1-9]|[12]\d|3[01])(?:T|$)/.exec(value ?? '');
  if (!match) return undefined;
  const [, year, month, day] = match;
  return { year, month, day: Number(day), label: months[Number(month) - 1] };
}

function documentMonth(document: LibraryDocument) {
  const storedMonth = dateParts(document.documentMonth ?? undefined);
  if (storedMonth) return storedMonth;
  // Older servers include the document's actual month in its display name.
  const named = /\|\s*([A-Za-z]+)\s+(\d{4})\s*$/.exec(document.name);
  const index = named ? months.findIndex((month) => month.toLowerCase() === named[1].toLowerCase()) : -1;
  if (named && index >= 0) return { year: named[2], month: String(index + 1).padStart(2, '0'), day: 1, label: months[index] };
  return dateParts(document.periodEnd);
}

export function documentPeriod(document: LibraryDocument, includeYear = false) {
  const start = dateParts(document.periodStart), end = dateParts(document.periodEnd);
  if (!start || !end) return document.description;
  const startLabel = `${start.day} ${start.label.slice(0, 3)}${start.year !== end.year ? ' ' + start.year : ''}`;
  return `${startLabel} – ${end.day} ${end.label.slice(0, 3)}${includeYear || start.year !== end.year ? ' ' + end.year : ''}`;
}

export function documentRow(document: LibraryDocument) {
  const group = libraryDocumentGroup(document);
  const month = documentMonth(document);
  const title = month ? `${month.label} ${month.year}` : document.name;
  const provider = document.provider?.trim() || document.description.split(' · ')[0]?.trim() || undefined;
  if (group === 'statements' || group === 'carFinance') {
    const account = [document.accountType?.trim(), /^\d{4}$/.test(document.accountLastFour ?? '') ? '•••• ' + document.accountLastFour : undefined].filter(Boolean).join(' · ');
    return { title: bankProviderPresentation(provider).label, subtitle: account || documentPeriod(document, true), provider, period: documentPeriod(document, true) };
  }
  return { title, subtitle: group === 'budgets' ? documentPeriod(document) : (provider || document.description), provider, period: documentPeriod(document, true) };
}

export function filterDocumentLibrary(rows: LibraryDocument[], group: LibraryDocumentGroup, query: string) {
  const terms = query.trim().toLowerCase().split(/\s+/).filter(Boolean);
  return rows.filter((doc) => {
    if (libraryDocumentGroup(doc) !== group) return false;
    const row = documentRow(doc);
    return terms.every((word) => [doc.name, doc.fileName, doc.description, row.title, row.subtitle, row.period].join(' ').toLowerCase().includes(word));
  });
}

export function groupDocumentLibrary(rows: LibraryDocument[], group: LibraryDocumentGroup) {
  const groups = new Map<string, { key: string; label: string; documents: LibraryDocument[] }>();
  for (const doc of rows) {
    const month = documentMonth(doc);
    const key = month ? (group === 'statements' || group === 'carFinance') ? month.year + '-' + month.month : month.year : '';
    const label = month ? (group === 'statements' || group === 'carFinance') ? month.label + ' ' + month.year : month.year : 'Other documents';
    const collection = groups.get(key) ?? { key, label, documents: [] };
    collection.documents.push(doc);
    groups.set(key, collection);
  }
  return [...groups.values()].sort((a, b) => b.key.localeCompare(a.key)).map((collection) => ({
    ...collection, documents: collection.documents.sort((a, b) => {
      const am = documentMonth(a), bm = documentMonth(b);
      const ak = am ? am.year + am.month : '', bk = bm ? bm.year + bm.month : '';
      return bk.localeCompare(ak) || (b.periodEnd ?? '').localeCompare(a.periodEnd ?? '') || documentRow(a).title.localeCompare(documentRow(b).title);
    }),
  }));
}
