import type { LibraryDocument, LibraryDocumentGroup } from '../models/LibraryDocument';

export function libraryDocumentGroup(document: LibraryDocument): LibraryDocumentGroup | undefined {
  switch (String(document.kind).toLowerCase()) {
    case '1': case 'budget': return !document.isStored ? 'budgets' : undefined;
    case '2': case 'payslip': return document.isStored ? 'payslips' : undefined;
    case '3': case 'statement': return document.isStored ? 'statements' : undefined;
    default: return undefined;
  }
}

export function filterDocumentLibrary(rows: LibraryDocument[], group: LibraryDocumentGroup, query: string) {
  const terms = query.trim().toLowerCase().split(/\s+/).filter(Boolean);
  return rows.filter((doc) => libraryDocumentGroup(doc) === group
    && terms.every((word) => (doc.name + ' ' + doc.fileName + ' ' + doc.description).toLowerCase().includes(word)));
}
