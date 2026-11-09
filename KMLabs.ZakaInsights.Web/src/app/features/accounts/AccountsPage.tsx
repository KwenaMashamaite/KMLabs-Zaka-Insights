import DeleteRounded from "@mui/icons-material/DeleteRounded";
import EditRounded from "@mui/icons-material/EditRounded";
import ReceiptLongRounded from "@mui/icons-material/ReceiptLongRounded";
import TuneRounded from "@mui/icons-material/TuneRounded";
import VisibilityRounded from "@mui/icons-material/VisibilityRounded";
import { Button, Dialog, DialogActions, DialogContent, DialogTitle, MenuItem, TextField } from "@mui/material";
import { useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";

import { api, preview } from "../../api/apiClient";
import type { Account } from "../../api/types";
import { EmptyState } from "../../shared/EmptyState";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";

const kindLabel = (kind: number) => kind === 2 ? "Credit" : kind === 3 ? "Savings" : "Transactional";
const providerLabel = (value: string) => value.toLowerCase() === "capitec" ? "Capitec" : value.toLowerCase() === "discovery" ? "Discovery" : value;
const monthLabel = (value: string | null) => value ? new Intl.DateTimeFormat("en-ZA", { month: "long", year: "numeric", timeZone: "UTC" }).format(new Date(value)) : "Not available";
const uploadedLabel = (value: string) => new Intl.DateTimeFormat("en-ZA", { day: "2-digit", month: "short", year: "numeric", hour: "2-digit", minute: "2-digit", hour12: false }).format(new Date(value)).replace(",", "");

export function AccountsPage() {
  const navigate = useNavigate();
  const { data: accounts, error, loading, reload } = useApiData((signal) => api.get<Account[]>("/api/financial-data/accounts", signal));
  const [selectedKey, setSelectedKey] = useState("");
  const [search, setSearch] = useState("");
  const [showFilters, setShowFilters] = useState(false);
  const [provider, setProvider] = useState("all");
  const [kind, setKind] = useState("all");
  const [editing, setEditing] = useState(false);
  const [editName, setEditName] = useState("");
  const [deleteAccount, setDeleteAccount] = useState(false);
  const [deleteStatement, setDeleteStatement] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState("");

  const visible = useMemo(() => (accounts ?? []).filter((account) => {
    const query = search.trim().toLowerCase();
    return (provider === "all" || account.provider.toLowerCase() === provider) &&
      (kind === "all" || String(account.kind) === kind) &&
      (!query || `${account.name} ${account.accountNumber} ${providerLabel(account.provider)} ${kindLabel(account.kind)}`.toLowerCase().includes(query));
  }), [accounts, kind, provider, search]);
  useEffect(() => {
    if (!visible.some((account) => `${account.provider}-${account.accountNumber}` === selectedKey)) {
      const first = visible[0];
      setSelectedKey(first ? `${first.provider}-${first.accountNumber}` : "");
    }
  }, [selectedKey, visible]);
  const selected = visible.find((account) => `${account.provider}-${account.accountNumber}` === selectedKey) ?? null;
  const history = [...(selected?.statementHistory ?? [])].sort((a, b) => b.month.localeCompare(a.month));
  const accountPath = selected ? `/api/financial-data/providers/${encodeURIComponent(selected.provider)}/accounts/${encodeURIComponent(selected.accountNumber)}` : "";

  const save = async () => {
    if (!selected || !editName.trim()) return;
    setBusy(true); setActionError("");
    try { await api.put(accountPath, { name: editName.trim() }); setEditing(false); reload(); }
    catch (caught) { setActionError(caught instanceof Error ? caught.message : "The account could not be updated."); }
    finally { setBusy(false); }
  };
  const removeAccount = async () => {
    if (!selected) return;
    setBusy(true); setActionError("");
    try { await api.delete(accountPath); setDeleteAccount(false); reload(); }
    catch (caught) { setActionError(caught instanceof Error ? caught.message : "The account could not be deleted."); }
    finally { setBusy(false); }
  };
  const removeStatement = async () => {
    if (!selected || !deleteStatement) return;
    const date = new Date(deleteStatement); setBusy(true); setActionError("");
    try { await api.delete(`${accountPath}/statements/${date.getUTCFullYear()}/${date.getUTCMonth() + 1}`); setDeleteStatement(null); reload(); }
    catch (caught) { setActionError(caught instanceof Error ? caught.message : "The statement could not be deleted."); }
    finally { setBusy(false); }
  };
  const viewTransactions = (month: string) => {
    const date = new Date(month);
    const from = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth(), 1));
    const to = new Date(Date.UTC(date.getUTCFullYear(), date.getUTCMonth() + 1, 0));
    navigate(`/transactions?provider=${encodeURIComponent(selected!.provider)}&accountNumber=${encodeURIComponent(selected!.accountNumber)}&from=${from.toISOString().slice(0, 10)}&to=${to.toISOString().slice(0, 10)}`);
  };

  if (loading) return <LoadingView label="Loading accounts…" />;
  return <section className="insights-page accounts-page">
    <div className="insights-header"><div className="reference-copy insights-copy"><p className="section-kicker">Accounts</p></div></div>
    <section className="insight-panel accounts-workspace">
      <div className="accounts-panel-header"><h2>Accounts</h2><Button variant="outlined" size="small" startIcon={<TuneRounded />} onClick={() => setShowFilters((value) => !value)}>{showFilters ? "Hide filters" : "Show filters"}</Button></div>
      {showFilters && <div className="accounts-filter-panel"><TextField select size="small" label="Provider" value={provider} onChange={(event) => setProvider(event.target.value)}><MenuItem value="all">All providers</MenuItem><MenuItem value="capitec">Capitec</MenuItem><MenuItem value="discovery">Discovery</MenuItem></TextField><TextField select size="small" label="Account type" value={kind} onChange={(event) => setKind(event.target.value)}><MenuItem value="all">All account types</MenuItem><MenuItem value="1">Transactional</MenuItem><MenuItem value="2">Credit</MenuItem><MenuItem value="3">Savings</MenuItem></TextField></div>}
      {(error || actionError) && <ErrorNotice message={error || actionError} />}
      <div className="accounts-layout">
        <aside className="accounts-list-panel"><div className="panel-subheading"><span>Account list</span><strong>{visible.length} total</strong></div><label className="list-search-box"><span aria-hidden="true">⌕</span><input type="search" placeholder="Search accounts" value={search} onChange={(event) => setSearch(event.target.value)} /></label><div className="budget-list accounts-list">{visible.length ? visible.map((account) => { const key = `${account.provider}-${account.accountNumber}`; return <button type="button" className={`account-list-item ${key === selectedKey ? "selected" : ""}`} key={key} onClick={() => setSelectedKey(key)}><span className="account-list-primary"><strong>{account.name}</strong><em>{account.accountNumber}</em></span><span className="account-pill-row"><i className="provider-pill">{providerLabel(account.provider)}</i><i className="account-kind-pill">{kindLabel(account.kind)}</i></span></button>; }) : <EmptyState title="No accounts found" detail="Try another search or adjust the selected filters." />}</div></aside>
        <section className="account-detail-panel">{!selected ? <EmptyState title="Select an account" detail="Account details will appear here." /> : <div className="account-detail-scroll">
          <div className="account-detail-header"><div><span>Selected account</span><h3>{selected.name}</h3><div className="account-detail-pills"><i className="provider-pill">{providerLabel(selected.provider)}</i><i className="account-kind-pill">{kindLabel(selected.kind)}</i></div></div><div className="account-detail-actions"><Button variant="outlined" startIcon={<EditRounded />} onClick={() => { setEditName(selected.name); setEditing(true); }}>Edit</Button><Button variant="outlined" color="error" startIcon={<DeleteRounded />} onClick={() => setDeleteAccount(true)}>Delete</Button></div></div>
          {selected.kind === 2 && <div className="account-facts-row"><div className="budget-stats account-specific-details"><div className="account-detail-card"><span>Credit limit</span><strong>{selected.creditLimit == null ? "Not available" : money(selected.creditLimit)}</strong></div></div></div>}
          {selected.kind === 3 && <div className="account-facts-row"><div className="budget-stats account-specific-details"><div className="account-detail-card"><span>Interest rate</span><strong>{selected.creditInterestRatePercent == null ? "Not available" : `${selected.creditInterestRatePercent.toFixed(2)}%`}</strong></div><div className="account-detail-card"><span>Notice period</span><strong>{selected.noticePeriodDays == null ? "Not applicable" : `${selected.noticePeriodDays} days`}</strong></div></div></div>}
          <div className="account-information-panel"><div className="account-type-heading"><span>Account information</span></div><div className="account-information-rows"><div><span>Account number</span><strong>{selected.accountNumber}</strong></div><div><span>Latest statement</span><strong>{monthLabel(selected.statementToDate)}</strong></div></div></div>
          <section className="statement-history-panel"><div className="statement-history-heading"><span>Statement upload history</span><strong>{history.length}</strong></div><div className="statement-history-list">{history.length ? history.map((statement, index) => <div className="statement-history-item" key={`${statement.month}-${index}`}><span className="statement-history-index">{index + 1}</span><span className="statement-history-details"><strong>{monthLabel(statement.month)}</strong><small>Uploaded {uploadedLabel(statement.uploadedAtUtc)}</small></span><span className="statement-history-actions">{statement.documentId != null && <Button size="small" variant="outlined" startIcon={<VisibilityRounded />} onClick={() => preview(`/api/documents/${statement.documentId}/content`)}>View document</Button>}<Button size="small" variant="outlined" startIcon={<ReceiptLongRounded />} onClick={() => viewTransactions(statement.month)}>View transactions</Button><Button size="small" variant="outlined" color="error" startIcon={<DeleteRounded />} onClick={() => setDeleteStatement(statement.month)}>Delete</Button></span></div>) : <EmptyState title="No statement history" detail="No statement periods are available for this account." />}</div></section>
        </div>}</section>
      </div>
    </section>
    <Dialog open={editing} onClose={() => !busy && setEditing(false)} fullWidth maxWidth="sm"><DialogTitle>Edit account</DialogTitle><DialogContent><TextField autoFocus fullWidth margin="dense" label="Account name" value={editName} onChange={(event) => setEditName(event.target.value)} /></DialogContent><DialogActions><Button onClick={() => setEditing(false)}>Cancel</Button><Button variant="contained" disabled={!editName.trim() || busy} onClick={save}>{busy ? "Saving…" : "Save account"}</Button></DialogActions></Dialog>
    <Dialog open={deleteAccount} onClose={() => !busy && setDeleteAccount(false)} fullWidth maxWidth="sm"><DialogTitle>Delete account?</DialogTitle><DialogContent><p className="account-delete-warning">This permanently deletes <strong>{selected?.name}</strong>, its imported statements and transaction data. This action cannot be undone.</p></DialogContent><DialogActions><Button onClick={() => setDeleteAccount(false)}>Cancel</Button><Button color="error" variant="contained" disabled={busy} onClick={removeAccount}>{busy ? "Deleting…" : "Delete account"}</Button></DialogActions></Dialog>
    <Dialog open={deleteStatement != null} onClose={() => !busy && setDeleteStatement(null)} fullWidth maxWidth="sm"><DialogTitle>Delete statement?</DialogTitle><DialogContent><p className="account-delete-warning">This permanently deletes the <strong>{deleteStatement ? monthLabel(deleteStatement) : ""}</strong> statement and its imported transaction data.</p></DialogContent><DialogActions><Button onClick={() => setDeleteStatement(null)}>Cancel</Button><Button color="error" variant="contained" disabled={busy} onClick={removeStatement}>{busy ? "Deleting…" : "Delete statement"}</Button></DialogActions></Dialog>
  </section>;
}
