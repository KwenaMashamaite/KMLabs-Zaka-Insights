import { useState } from "react";
import { api, download, preview } from "../../api/apiClient";
import type { DocumentInfo } from "../../api/types";
import { Dropdown } from "../../shared/Dropdown";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { useApiData } from "../../shared/useApiData";

export function DocumentsPage() {
  const state = useApiData((signal) => api.get<DocumentInfo[]>("/api/documents", signal));
  const [kind, setKind] = useState("budget"), [search, setSearch] = useState(""), [selectedId, setSelectedId] = useState<string | null>(null), [message, setMessage] = useState(""), [error, setError] = useState("");
  if (state.loading) return <LoadingView label="Loading documents..." />;
  const kinds = [...new Set((state.data ?? []).map((item) => item.kind))];
  const visible = (state.data ?? []).filter((item) => (!kind || item.kind.toLowerCase().includes(kind.toLowerCase())) && `${item.name} ${item.description}`.toLowerCase().includes(search.toLowerCase()));
  const selected = visible.find((item) => String(item.id) === selectedId) ?? null;
  const path = (item: DocumentInfo, shouldDownload: boolean) => `${item.isStored ? "/api/documents/stored" : "/api/documents"}/${encodeURIComponent(item.id)}?download=${shouldDownload}`;
  const email = async (item: DocumentInfo) => { setError(""); try { await api.post(`/api/documents/${encodeURIComponent(item.id)}/email`, {}); setMessage(`${item.name} was queued for email delivery.`); } catch (caught) { setError(caught instanceof Error ? caught.message : "The document could not be emailed."); } };
  return <section className="insights-page documents-page"><div className="insights-header"><div className="reference-copy insights-copy"><p className="section-kicker">Documents</p></div></div><section className="insight-panel documents-workspace"><div className="panel-heading transactions-heading"><h2>Documents</h2><div className="insights-actions"><button className="app-outline-button">Email report so far</button><Dropdown label="Document type" ariaLabel="Document type" value={kind} options={kinds.map((value) => ({ value, label: documentType(value) }))} onChange={setKind} /></div></div>{(state.error || error) && <ErrorNotice message={state.error || error} />}{message && <div className="notice notice-success">{message}</div>}<div className="documents-shell"><aside className="documents-list-panel" aria-label="Available documents"><div className="panel-subheading"><span>{documentType(kind)}</span><strong>{visible.length}</strong></div><input type="search" aria-label="Search documents" value={search} onChange={(event) => setSearch(event.target.value)} />{visible.map((item) => <button key={`${item.kind}-${item.id}`} className={selected?.id === item.id ? "selected" : ""} onClick={() => setSelectedId(String(item.id))}><strong>{item.name}</strong><small>{shortDate(item.periodStart)} - {shortDate(item.periodEnd)}</small></button>)}</aside><section className="documents-detail-panel">{!selected ? <div className="budget-empty-state"><strong>Select a document</strong><span>Choose a document to view its details.</span></div> : <><div className="documents-detail-header"><h3>{selected.name}</h3><span>{selected.description}</span><small>{shortDate(selected.periodStart)} - {shortDate(selected.periodEnd)}</small></div><div className="document-actions"><button onClick={() => preview(path(selected, false))}>Preview</button><button onClick={() => download(path(selected, true), selected.fileName)}>Download</button><button onClick={() => email(selected)}>Email</button></div></>}</section></div></section></section>;
}
function shortDate(value: string) { const [y, m, d] = value.slice(0, 10).split("-").map(Number); return new Date(y, m - 1, d).toLocaleDateString("en-ZA", { day: "2-digit", month: "short", year: "numeric" }); }
function documentType(value: string) { return value.toLowerCase().includes("budget") ? "Budgets" : value.charAt(0).toUpperCase() + value.slice(1); }
