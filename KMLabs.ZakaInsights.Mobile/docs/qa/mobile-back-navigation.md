# Mobile Back navigation

Audit of the shared tab/stack wiring, local page states and Android Back handlers for #460. The behaviours below were traced in the previously merged Mobile source and covered by the focused navigation tests where practical. Phone/Android integration QA remains pending.

| Entry path | Back target and retained context |
| --- | --- |
| Settings → search → result | Back restores the original filtered results. Clearing search returns to the prior Settings panel. |
| Settings → Reports → Generation → Included sections action | Back returns to Generation. Selecting peer tabs directly does not create a Back step. |
| Transactions → full Split → Edit a line | Hardware Back, like the line editor's visible Back, closes only the line editor and keeps the staged split. A line opened directly from the ledger keeps its normal route Back. |
| Budgets → Edit item → Classification → Components | Back follows the existing component/classification cancellation sequence. The hardware handler only runs while that form is focused and no longer captures Back in another workspace. |
| Chat → linked transaction or budget item; Insights → linked transaction | Back pops the linked detail and focuses the originating workspace without resetting its existing screen or filter state. An in-workspace detail still pops to its own stack parent. |
| Reports → open a period or item | The linked budget record supports a return to More without resetting Reports. Preserve the provided origin when #464 moves History into a tab. |

Normal navigation stacks (including Budget relationship drill-down and Accounts document/statement screens), Loan and Salary peer tabs, and the existing app-wide Back fallback are unchanged. Modal dismissal, writer guards and existing confirmation behaviour remain in place.
