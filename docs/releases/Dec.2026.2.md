# ZakaInsights Dec.2026.2

## Release overview

Dec.2026.2 introduces personalised financial Insights on Android, using your imported records to explain what has changed, why it matters and what you may want to look at next. Vehicle finance joins the supported financial records, and the redesigned Loans & Credit and Documents experiences make it easier to review your obligations and find your statements. Budgeting now gives you more control over recurring allocations, separates planned spending from actual activity, and lets you delete an unfinalized period. The transaction, chart, upload and chat experiences have also been improved.

## Versions

| Project | Dec.2026.1 | Dec.2026.2 |
| --- | ---: | ---: |
| Backend | 2.1.0 | 2.3.0 |
| Web | 1.5.0 | 1.6.0 |
| Mobile | 2.2.0 | 2.4.0 |

## Backend — v2.3.0

### New

- Added personalised financial insights based on imported records, including cash flow, spending behaviour, budgets, savings, debt and credit, financial position and banking fees. Findings are prioritised by significance, with supporting transactions and explanations where the records provide sufficient evidence. Insights work independently of Mashankura and do not require AI.
- Added Volkswagen Financial Services instalment-sale statement imports. Track supported agreements, vehicle information, outstanding capital, contract balances, repayment terms, statement activity and reported instalments. Outstanding capital is included in combined debt totals.
- Added the ability to delete unfinalized budgets while preserving imported transactions and unrelated periods.
- Added a review of eligible recurring budget items before creating a period so you can select which to carry forward and adjust their planned amounts.

### Improvements and fixes

- Recurring items can carry forward into a consecutive budget period even when you create it late. A skipped month does not carry over the previous allocations; you can still create the new period after reviewing a warning.
- Planned allocations cannot exceed the budget amount. Actual spending can exceed it, and unallocated transactions remain visible separately so you can identify spending not yet covered by a budget item.
- Financial comparisons use comparable covered periods, distinguish missing records from zero activity and account for internal transfers, transaction splits and fees without counting them twice. Projections are identified separately from actual results.
- Matched transfers retain their shared match identity so you can identify the related transactions in the ledger. Budget transaction actions use the underlying transaction records.
- Improved document identification when the associated account, provider and statement period are available.
- Fixed the default financial chat configuration so existing conversations can continue without a conflicting provider history.

## Web — v1.6.0

### Budgets

- Choose a budget period, including an earlier month, and review the eligible recurring items and amounts before saving. A warning explains when skipping a month means recurring items will not carry forward.
- Delete an unfinalized budget after confirming the action. Finalized periods remain read-only.
- See planned spending separately from actual spending in the breakdown, with unallocated activity shown only as actual spending when it exists.

### Uploads and documents

- Import supported Volkswagen Financial Services statements through Uploads. When document retention is enabled, find the protected statement PDF in Documents using the existing document password and access controls.

## Mobile — v2.4.0

### Insights and Loans & Credit

- Redesigned Insights around the most relevant findings for your finances rather than fixed observations. See whether your income covers your spending, how spending and income have changed, where money is going and which budget, savings or debt developments deserve attention.
- Drill down into spending and income changes, categories, merchant activity and supporting transactions. Where the records support it, understand whether a change reflects more payments, different average payment amounts or unusual expenses.
- View your latest recorded net financial position separately from selected-period activity. Positive progress, risks, stable circumstances and insufficient-data states are represented without misleading comparisons.
- Redesigned Loans & Credit overview and credit-card views with reported debt composition, credit utilisation and outstanding amounts. Vehicle finance includes agreement selection, repayment progress, agreement terms, statement history, capital trends and statement transaction details.
- Import car finance statements from Uploads or the Loans & Credit workflow. Open a retained statement using the existing protected document experience when available.

### Budget planning and item details

- Continue without a payslip by entering your take-home amount manually after reviewing why the payslip is normally used.
- Choose and adjust recurring items before saving a new period, receive a warning when skipping an intervening month, and delete unfinalized budgets.
- The redesigned budget item creation form is now also used when editing. Choose matching bank categories and exact descriptions available across every selected bank; custom categories remain available across providers. Field guidance follows the standard information controls.
- Review a budget item's period, limits, actual spending and progress together in Overview. Open the Actions menu to edit or remove eligible items. System-managed items remain identifiable and read-only, with their explanation in the Overview tab.
- Explore daily spending in bar or line form, category breakdowns with bars or pie charts, and past recurring budgets in Spending History. Supporting chart values are available inside their respective chart cards.
- The Setup tab brings period details, rules and relationships together with linked category and budget item information, provider icons and expandable matching rules.
- Planned breakdowns exclude unallocated spending. Actual breakdowns include it only when unmatched transactions exist; the unallocated system item remains available in the budget list.
- Budget item transactions use the same cards and actions as the Transactions ledger. Closing the actions menu no longer reloads the list unnecessarily, and changes return to the originating budget item and refresh its relevant information.

### Transactions and financial artwork

- Matched same-bank and cross-bank transfers show a subtle number shared by the related transaction cards, making it easier to identify both sides.
- Saved transaction names have their own tab under Transactions. Account selectors show masked account numbers beneath account names, date selectors show their relevant choices, and Reset filters appears only when filters are active.
- Redesigned Transaction Summary with net movement, leading spending categories, nine graph options and in-card chart values.
- Expanded the searchable illustrated icon catalogue to 204 choices across 28 sections, available for transaction categories and budget items. Added Education, Family, Subscriptions and Friends choices, including professional certification, family support, shared expenses and social activities. Fixed valid illustrations that previously fell back to the uncategorised icon.

### Documents and uploads

- Redesigned Documents with searchable, grouped lists, contextual document actions, clearer account and period information, and separate Preview and Download PDF actions without an additional share option.
- Refined document-password and report-email flows. Storage explanations are shown inside the relevant tab panel when originals will not be retained.
- Android keeps user-initiated document imports active during ordinary app switching using an ongoing import notification. Force-stopping the app, signing out, or losing connectivity can still interrupt an import.
- Retry individual definitively failed or unsent files from their result cards without re-uploading successful files. An unconfirmed outcome is not automatically retried, to avoid duplicating an import that may already have succeeded.

### Chat and usability

- The keyboard moves the message input above it, with aligned attachment, microphone and send controls. The app preserves the conversation and avoids duplicate failure notices.
- Continue an existing conversation after an error rather than having to start over. For unconfirmed responses, check their status or explicitly continue without replaying a potentially completed action.
- Improved tab scrolling, chart selector spacing, navigation and integrated information panels throughout the app. Existing success confirmations appear briefly at the bottom of the screen for two seconds rather than as persistent notices.
- Updated the About guide for vehicle finance imports and the expanded functionality.

## Data and rollout considerations

- The release adds vehicle finance storage through an additive database migration that runs when the updated Backend starts. Existing imported records are preserved.
- Document retention for car finance statements is independently controlled and disabled by default. Statement data is still processed and retained when the original PDF is discarded; the document-password requirement remains.
- Existing scheduled budget periods are not retroactively populated with recurring items. Review your selected allocations when creating new periods.
- The updated Backend is required for the new Insights, vehicle finance and transaction workflows in Mobile and for car finance imports in Web. Values reflect imported financial records, not live bank feeds.
- The Android APK for this release is `ZakaInsights-v2.4.0-build.38.apk`. Install it from the assets on the official release page once published.

## Verification

The production candidate is commit [`093b850`](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/commit/093b850e865f61cd0829a44ec994ca968410212e).

- [API CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/51940321429) passed, including solution build, automated tests and API container publication.
- [Mobile CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/51940321451) passed, including TypeScript validation, Android EAS build and APK publication.
- [Web CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/51930468738) passed on [`4e55b47`](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/commit/4e55b47589d4808a43ff6beb7265ca1fb87bec77), including Web build and container publication. The subsequent production fix changed only an API integration test and Mobile About sources/tests; the Web workflow did not trigger because no applicable files changed.
- Render production deployment and API migration completion remain to be confirmed before the official tag and release are published. Physical-device validation is separate from CI.

## Related work

- Budget creation and allocation: [consecutive periods (#594)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/594), [delete unfinalized periods (#595)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/595), [manual-entry guidance (#596)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/596), [planned and actual breakdown (#639)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/639), [recurring allocation review (#640)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/640).
- Mobile transactions and budget details: [numbered transfers (#607)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/607), [transaction actions (#613)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/613), [Transaction Summary (#614)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/614), [Overview (#615)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/615), [Setup (#617)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/617), [Spending History (#619)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/619), [action return (#631)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/631).
- Uploads and documents: [background imports (#627)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/627), [per-file retry (#630)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/630), [Documents redesign (#648)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/648).
- Artwork and chat: [category icons (#633)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/633), [budget icons (#642)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/642), [Friends (#644)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/644), [chat composer (#637)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/637), [chat continuation (#638)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/638), [chat response fix (#646)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/646).
- New capabilities: [personalised Insights (#650)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/650), [car finance import (#652)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/652), [Loans & Credit redesign (#654)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/654).
- Production promotions [#606](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/606), [#623](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/623), [#625](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/625), [#636](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/636), [#656](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/656) and [#658](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/658).
