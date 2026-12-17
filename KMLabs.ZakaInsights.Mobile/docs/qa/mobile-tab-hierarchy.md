# Mobile tab hierarchy

Primary panel tabs are unfilled. Nested panel tabs use the same compact, bordered, theme-aware scrolling control as PerfRevMate Settings. Settings keeps its shared layout and search; subsection tabs appear directly beneath the primary row when there is more than one subsection.

| Nested navigation group | Views to check |
| --- | --- |
| Budget item Overview | Transactions, Daily spend, Breakdown |
| Budget item Spending history | Periods, Bars, Trend, Budget vs actual |
| Budget reports Budget health | Analysis and Item details |
| Salary history | Overview, Salary increase, Annual salary |
| Payslip detail | Available line-item views |
| Transaction Categories | Managed and Derived entry points |
| Settings | General, Notifications, Reports and AI Chat subsections |

The audit covers all Mobile TSX navigation consumers, including direct uses of shared controls. Top-level tabs, bottom navigation, and segmented inputs (for example chart display and theme choices) keep their existing styles.

For device QA, verify both themes, a narrow viewport and increased system text size; scroll to the last tab, select it, and check that its content and selected state update. Settings search should hide both tab rows until the search is cleared or a result is selected. Visually compare Settings subsections with PerfRevMate on the same device.
