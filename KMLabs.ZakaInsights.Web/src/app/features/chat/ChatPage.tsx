import SendRounded from "@mui/icons-material/SendRounded";
import { CircularProgress } from "@mui/material";
import { type FormEvent, useState } from "react";

import { rawApiRequest } from "../../api/apiClient";
import { ErrorNotice } from "../../shared/ErrorNotice";

interface FinancialResponse {
  summary: string;
  metrics: Array<{ label: string; value: string; context?: string }>;
  details: string[];
  highlights: Array<{
    title?: string;
    message?: string;
    text?: string;
    tone?: string;
  }>;
  sources: Array<{ title: string; url: string }>;
  table?: { columns: string[]; rows: string[][] } | null;
}
interface Message {
  role: "user" | "assistant";
  text?: string;
  response?: FinancialResponse;
}
interface AgentResponse {
  sessionId: string;
  response: FinancialResponse;
}

export function ChatPage() {
  const [messages, setMessages] = useState<Message[]>([]);
  const [draft, setDraft] = useState("");
  const [sessionId, setSessionId] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const send = async (event: FormEvent) => {
    event.preventDefault();
    const message = draft.trim();
    if (!message || busy) return;
    setMessages((current) => [...current, { role: "user", text: message }]);
    setDraft("");
    setBusy(true);
    setError("");
    try {
      const result = await rawApiRequest<AgentResponse>("/api/agent/chat", {
        method: "POST",
        body: JSON.stringify({ message, images: [], sessionId }),
      });
      setSessionId(result.sessionId);
      setMessages((current) => [
        ...current,
        { role: "assistant", response: result.response },
      ]);
    } catch (caught) {
      setError(
        caught instanceof Error
          ? caught.message
          : "Zaka could not answer right now.",
      );
    } finally {
      setBusy(false);
    }
  };
  return (
    <div className="chat-page">
      <header className="chat-header">
        <div>
          <p className="section-kicker">Zaka assistant</p>
          <h1>Ask about your money</h1>
          <p>Explore your imported financial data in plain language.</p>
        </div>
        <button
          className="secondary-button"
          onClick={() => {
            setMessages([]);
            setSessionId(null);
          }}
        >
          New conversation
        </button>
      </header>
      <section className="chat-thread" aria-live="polite">
        {!messages.length && (
          <div className="chat-welcome">
            <h2>What would you like to understand?</h2>
            <p>
              Try “How is my current budget tracking?” or “What changed in my
              spending?”
            </p>
          </div>
        )}
        {messages.map((message, index) =>
          message.role === "user" ? (
            <div className="chat-message user" key={index}>
              {message.text}
            </div>
          ) : (
            <FinancialAnswer key={index} response={message.response!} />
          ),
        )}
        {busy && (
          <div className="chat-message assistant busy">
            <CircularProgress size={18} /> Reviewing your financial data…
          </div>
        )}
        {error && <ErrorNotice message={error} />}
      </section>
      <form className="chat-composer" onSubmit={send}>
        <textarea
          value={draft}
          onChange={(event) => setDraft(event.target.value)}
          placeholder="Ask Zaka about your finances…"
          rows={2}
        />
        <button
          type="submit"
          disabled={busy || !draft.trim()}
          aria-label="Send message"
        >
          <SendRounded />
        </button>
      </form>
    </div>
  );
}

function FinancialAnswer({
  response,
}: {
  readonly response: FinancialResponse;
}) {
  return (
    <article className="chat-message assistant">
      <p className="answer-summary">{response.summary}</p>
      {response.metrics?.length > 0 && (
        <div className="answer-metrics">
          {response.metrics.map((metric, index) => (
            <div key={index}>
              <span>{metric.label}</span>
              <strong>{metric.value}</strong>
              {metric.context && <small>{metric.context}</small>}
            </div>
          ))}
        </div>
      )}
      {response.highlights?.map((item, index) => (
        <div className="answer-highlight" key={index}>
          <strong>{item.title}</strong>
          <span>{item.message ?? item.text}</span>
        </div>
      ))}
      {response.details?.length > 0 && (
        <ul>
          {response.details.map((detail, index) => (
            <li key={index}>{detail}</li>
          ))}
        </ul>
      )}
      {response.table && (
        <div className="table-scroll">
          <table>
            <thead>
              <tr>
                {response.table.columns.map((column) => (
                  <th key={column}>{column}</th>
                ))}
              </tr>
            </thead>
            <tbody>
              {response.table.rows.map((row, index) => (
                <tr key={index}>
                  {row.map((cell, cellIndex) => (
                    <td key={cellIndex}>{cell}</td>
                  ))}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {response.sources?.length > 0 && (
        <div className="answer-sources">
          Sources:{" "}
          {response.sources.map((source) => (
            <a
              key={source.url}
              href={source.url}
              target="_blank"
              rel="noreferrer"
            >
              {source.title}
            </a>
          ))}
        </div>
      )}
    </article>
  );
}
