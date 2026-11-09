import { useState } from "react";

import { api } from "../../api/apiClient";
import type { CreditCardOverview, LoanOverview } from "../../api/types";
import { ErrorNotice } from "../../shared/ErrorNotice";
import { LoadingView } from "../../shared/LoadingView";
import { money } from "../../shared/format";
import { useApiData } from "../../shared/useApiData";

export function LoansPage() {
  const state = useApiData(async (signal) => { const [loans, cards] = await Promise.all([api.get<LoanOverview>("/api/loans", signal), api.get<CreditCardOverview>("/api/loans/credit-cards", signal)]); return { loans, cards }; });
  const [view, setView] = useState<"overview" | "cards" | "car">("overview");
  if (state.loading) return <LoadingView label="Loading loans..." />;
  if (state.error || !state.data) return <ErrorNotice message={state.error || "Loan data is unavailable."} />;
  const { loans, cards } = state.data;
  return <section className="insights-page loans-page"><div className="insights-header"><div className="reference-copy insights-copy"><p className="section-kicker">Loans</p></div></div><section className="insight-panel loans-workspace"><div className="panel-heading transactions-heading"><h2>Loans &amp; credit</h2><div className="mud-button-group-root"><button className={view === "overview" ? "active-view-button" : ""} onClick={() => setView("overview")}>Overview</button><button className={view === "cards" ? "active-view-button" : ""} onClick={() => setView("cards")}>Credit cards</button><button className={view === "car" ? "active-view-button" : ""} onClick={() => setView("car")}>Car finance</button></div></div>{view === "overview" ? <section><h3>Debt overview</h3><div className="headline-value"><span>Total debt</span><strong>{money(loans.totalDebt)}</strong></div><article className="panel"><h3>Debt breakdown</h3><span>Share of total debt</span><div className="simple-list">{loans.categories.map((item) => <div key={item.category}><span>{item.displayName ?? item.name ?? item.category}</span><strong>{(item.percentage ?? 0).toLocaleString("en-ZA", { minimumFractionDigits: 1 })}% {money(item.amountOwed ?? item.totalDebt ?? item.amount)}</strong></div>)}</div></article></section> : view === "cards" ? <CreditCards cards={cards} /> : <div className="budget-empty-state"><strong>Car finance is not implemented yet</strong><span>Your car-finance information will appear here when this option becomes available.</span></div>}</section></section>;
}

function CreditCards({ cards }: { readonly cards: CreditCardOverview }) {
  const status = cards.overallUtilizationPercent < 30 ? "Healthy" : cards.overallUtilizationPercent <= 50 ? "Watch" : "High";
  return <section className="credit-card-overview"><h3>Credit card overview</h3><div className="salary-summary-grid"><Metric label="Combined credit limit" value={cards.combinedCreditLimit} /><Metric label="Total owed" value={cards.totalOwed} /><Metric label="Available credit" value={cards.availableCredit} /></div><div className="panel-subheading"><span>Credit cards</span><strong>{cards.creditCards.length} total</strong></div><div className="credit-card-list">{cards.creditCards.map((card) => <article key={`${card.provider}-${card.maskedAccountNumber}`}><h4>{card.providerName}</h4><span>•••• {card.maskedAccountNumber.slice(-4)}</span><Metric label="Credit limit" value={card.creditLimit} /><Metric label="Owed" value={card.amountOwed} /><div><span>Utilization</span><strong>{card.utilizationPercent.toLocaleString("en-ZA", { minimumFractionDigits: 1 })}%</strong></div><Metric label="Available" value={card.availableCredit} /><div><span>Data through</span><strong>{longDate(card.dataThrough)}</strong></div></article>)}</div><article className="credit-health-card"><span>Credit health</span><strong>{status}</strong><b>{cards.overallUtilizationPercent.toLocaleString("en-ZA", { minimumFractionDigits: 1 })}%</b><i>30%</i><p>{status === "Healthy" ? "Your utilization is below 30%." : "Your utilization is above 30%. Reducing the balance can improve your credit health."}</p><small>Under 30% Healthy · 30%–50% Watch · Above 50% High</small></article></section>;
}
function Metric({ label, value }: { readonly label: string; readonly value: number }) { return <div><span>{label}</span><strong>{money(value)}</strong></div>; }
function longDate(value: string) { const [y, m, d] = value.slice(0, 10).split("-").map(Number); return new Date(y, m - 1, d).toLocaleDateString("en-ZA", { day: "numeric", month: "long", year: "numeric" }); }
