import CloseRounded from "@mui/icons-material/CloseRounded";
import UploadFileRounded from "@mui/icons-material/UploadFileRounded";
import { Alert, Button, MenuItem, TextField } from "@mui/material";
import { type ChangeEvent, type DragEvent, useEffect, useRef, useState } from "react";

import { api } from "../../api/apiClient";

type Mode = "Statements" | "Transactions" | "Payslips" | "Benefits";
type Result = { fileName: string; success: boolean; message: string };
const modes: Mode[] = ["Statements", "Transactions", "Payslips", "Benefits"];
const choices = {
  Statements: [{ id: "capitec", name: "Capitec", endpoint: "/api/capitec-bank/statements/import/pdf" }, { id: "discovery", name: "Discovery Bank", endpoint: "/api/discovery-bank/statements/import/pdf" }],
  Transactions: [{ id: "discovery", name: "Discovery Bank", endpoint: "/api/discovery-bank/transactions/import/csv" }],
  Payslips: [{ id: "Sage", name: "Sage", endpoint: "/api/salary/payslips/import/Sage" }],
  Benefits: [{ id: "StandardBank", name: "Standard Bank", endpoint: "/api/benefits/PetrolCard/import/StandardBank" }],
} as const;

export function UploadsPage() {
  const input = useRef<HTMLInputElement>(null);
  const [mode, setMode] = useState<Mode>("Statements");
  const [provider, setProvider] = useState("capitec");
  const [files, setFiles] = useState<File[]>([]);
  const [busy, setBusy] = useState(false);
  const [status, setStatus] = useState("");
  const [results, setResults] = useState<Result[]>([]);
  const [dragging, setDragging] = useState(false);
  useEffect(() => { setProvider(choices[mode][0].id); setFiles([]); setStatus(""); setResults([]); }, [mode]);
  const active = choices[mode].find((item) => item.id === provider) ?? choices[mode][0];
  const isCsv = mode === "Transactions";
  const selectFiles = (list: FileList | null) => { setFiles(Array.from(list ?? []).slice(0, 20)); setStatus(""); setResults([]); };
  const drop = (event: DragEvent) => { event.preventDefault(); setDragging(false); selectFiles(event.dataTransfer.files); };
  const upload = async () => {
    if (!files.length) return;
    setBusy(true); setStatus(""); setResults([]);
    const next: Result[] = [];
    for (const file of files) {
      const form = new FormData(); form.append("file", file, file.name);
      try { await api.upload(active.endpoint, form); next.push({ fileName: file.name, success: true, message: "Imported successfully." }); }
      catch (caught) { next.push({ fileName: file.name, success: false, message: caught instanceof Error ? caught.message : "The document could not be imported." }); }
    }
    setResults(next);
    if (next.some((item) => item.success)) setFiles([]);
    if (!next.some((item) => item.success)) setStatus(mode === "Transactions" ? "No transaction files could be imported." : `No ${mode.toLowerCase()} could be imported.`);
    setBusy(false);
  };
  const chooseLabel = files.length === 0 ? (mode === "Statements" ? "Choose statements" : mode === "Transactions" ? "Choose transactions CSV" : mode === "Payslips" ? "Choose payslips" : "Choose benefit statements") : files.length === 1 ? files[0].name : `${files.length} ${mode === "Transactions" ? "transaction files" : mode.toLowerCase()} selected`;
  const help = files.length ? (isCsv ? "Click or drop more CSV files to add them." : "Click or drop more PDFs to add them.") : `Drag and drop ${isCsv ? "CSV transaction files" : mode === "Payslips" ? "PDF payslips" : mode === "Benefits" ? "PDF benefit statements" : "PDF statements"} here, or click to browse.`;
  const button = busy ? "Uploading..." : mode === "Transactions" ? "Upload transactions" : files.length <= 1 ? `Upload ${mode === "Payslips" ? "payslip" : mode === "Benefits" ? "benefit statement" : "statement"}` : `Upload ${mode === "Payslips" ? "payslips" : mode === "Benefits" ? "benefit statements" : "statements"}`;

  return <section className="reference-page uploads-reference">
    <div className="reference-copy"><p className="section-kicker">Uploads</p><h1>Add your records.</h1><p>Upload official statements or transactions so ZakaInsights can prepare your insights.</p></div>
    <div className="reference-visual upload-visual"><section className="upload-card">
      <div className="upload-tabs" role="tablist" aria-label="Upload type">{modes.map((item) => <button type="button" role="tab" aria-selected={mode === item} className={`upload-tab ${mode === item ? "active-view-button" : ""}`} key={item} onClick={() => setMode(item)}>{item}</button>)}</div>
      {mode === "Benefits" && <TextField select fullWidth label="Benefit" value="PetrolCard"><MenuItem value="PetrolCard">Petrol card</MenuItem></TextField>}
      <TextField select fullWidth label={mode === "Statements" || mode === "Transactions" ? "Bank" : "Provider"} value={provider} onChange={(event) => { setProvider(event.target.value); setFiles([]); }}>{choices[mode].map((item) => <MenuItem value={item.id} key={item.id}>{item.name}</MenuItem>)}</TextField>
      <input ref={input} hidden type="file" multiple accept={isCsv ? ".csv,text/csv" : ".pdf,application/pdf"} onChange={(event: ChangeEvent<HTMLInputElement>) => selectFiles(event.target.files)} />
      <button type="button" className={`drop-zone ${dragging ? "dragging" : ""}`} onClick={() => input.current?.click()} onDragOver={(event) => { event.preventDefault(); setDragging(true); }} onDragLeave={() => setDragging(false)} onDrop={drop} aria-label={`Choose or drop ${mode.toLowerCase()}`}>
        {files.length > 0 && <span className="remove-file-button" role="button" aria-label="Remove selected file" onClick={(event) => { event.stopPropagation(); setFiles([]); if (input.current) input.current.value = ""; }}><CloseRounded fontSize="small" /></span>}
        <span className="upload-avatar"><UploadFileRounded /></span><strong className="file-name">{chooseLabel}</strong><span className="file-meta">{help}</span>
      </button>
      <Button fullWidth size="large" variant="contained" disabled={busy || !files.length} onClick={upload}>{button}</Button>
      {busy && <><span className="uploading-copy">Uploading {mode.toLowerCase()}...</span><progress /></>}
      {!busy && status && <Alert severity="error" onClose={() => setStatus("")}>{status}</Alert>}
      {!busy && results.length > 0 && <div className="upload-result-list">{results.map((result) => <div className={`upload-result-row ${result.success ? "success" : "error"}`} key={result.fileName}><strong>{result.fileName}</strong><small>{result.message}</small></div>)}</div>}
    </section></div>
  </section>;
}
