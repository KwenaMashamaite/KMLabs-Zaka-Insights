# ZakaInsights Dec.2026.1

## Release overview

This is the **first official release of ZakaInsights** for Web and Android. It brings supported bank statements, transaction exports, payslips and petrol-card statements into one place so you can see where your money went, plan the next pay period, and follow your progress. The figures come from the records you import, not live banking feeds. ZakaInsights does not make bank payments or move money between your accounts.

## Versions

| Project | Dec.2026.1 |
| --- | ---: |
| Backend | 2.1.0 |
| Web | 1.5.0 |
| Mobile | 2.2.0 |

This is the first official production release. The Android APK is Build 32.

## Backend — v2.1.0

### Bring your financial records together

- Import **Capitec Bank and Discovery Bank PDF statements**, **Discovery Bank CSV transaction exports**, **Sage PDF payslips**, and **Standard Bank PDF petrol-card benefit statements**. For a protected source PDF, enter the password for that file if prompted. It may differ from your ZakaInsights document password.
- Use imported transaction dates, amounts, fees, balances and account details throughout the app. Rename accounts and organise transactions without changing your original bank records. Eligible same-bank and cross-bank transfers can be matched so movements between your own accounts don’t inflate income or spending totals.
- Correct transaction names, descriptions or categories, split eligible payments, and use category and transfer rules to organise recurring activity. Transaction splits preserve the original source record.

### Plan, track and report

- Create a budget for a selected pay period, even if you’re paid early and the payslip hasn’t arrived. Enter your planned amount and pay day yourself. When available, the previous month’s net pay is an editable suggestion. Uploading a payslip later won’t overwrite a budget you’ve already created.
- Use spending limits, minimum targets and recurring items. Match actual activity using category groups, rule conditions and included or excluded budget items. Unallocated activity stays visible, and finalizing makes the period read-only.
- Track savings goals and monthly targets against eligible accounts. Allocate recorded savings to a goal or target; this records progress in ZakaInsights and does not transfer money.
- Generate password-protected budget reports and, where available, choose report sections or schedule delivery to your registered email. When original-file storage is disabled, imports still keep the extracted records and budget reports can still be generated and downloaded. The app tells you when files won’t be retained.

### Get help while staying in control

- Ask **Mashankura**, the financial assistant, about spending, balances, budgets, salary or other supported records. It can link you to the underlying records and propose supported changes to transactions, rules, categories, budgets, savings and other eligible areas.
- Decide which data and actions the assistant can access. Review and approve or reject proposed changes, including grouped changes where supported. Important actions still require review. You can manage conversation history and context, and public web search is opt-in and intended for public questions, not private records.
- Sign in with email verification where required and recover access through the password reset flow. A separate document password protects eligible PDFs. Personal access tokens are available for supported integrations where enabled.

## Web — v1.5.0

### Explore and organise your finances

- Start from Home or the financial overview to see balances, money in and out, fees, net movement and trends. Filter by period or account, compare category breakdowns, and open the transactions behind a total.
- In **Accounts**, browse imported transaction, savings and credit accounts, review masked account details and the latest available statement information, and compare credit usage over time.
- In **Transactions**, review and sort the ledger, split an eligible payment across categories, and correct or revert transaction changes. Build category groups by combining or excluding categories, and use matching and future-import rules to organise similar activity. Configure transfer matching in Settings.

### Plan a pay period and follow progress

- In **Budgets**, create a period with your own amount or use the payslip suggestion, set minimum targets or spending limits, carry regular items forward, and see targets, actual spending, variances and unallocated transactions.
- In **Salary**, open payslips, inspect earnings, deductions, employer contributions and net pay, and compare reported values across pay periods. In **Savings**, track account totals, goal progress and recorded contributions.
- In **Reports**, read a budget snapshot, compare outcomes such as overspending and unmet targets, and trace totals to individual items. Use **Documents** to find and download available protected PDFs, or email eligible reports. **Uploads** explains the supported files and whether originals will be kept.

### Use chat and manage preferences

- Follow Mashankura’s progress in Chat, dictate a question where available, queue a follow-up or interrupt an active reply, and open the records in its answer. Review proposed changes before they’re applied, and manage saved conversations and chat preferences.
- Adjust transfer matching, reminders, report delivery and document security in Settings. The illustrated **About** guide explains how imports, accounts, transactions, budgets, savings, reports and chat fit together.

## Mobile — v2.2.0

### Home, navigation and accessibility

- The Android app opens with a financial snapshot: swipe between reported account balances, expand the balance breakdown, see cash flow and recent activity, and jump to common tasks. **Home, Chat, Transactions and Budgets** have their own places in the main navigation; the other workspaces are under **More**.
- Choose Light, Dark or your device’s theme. Light and Dark have their own backdrops. Loading, empty lists and no search results now have distinct displays, separate from warnings and action feedback. The searchable **About** guide covers the app and its settings.

### Budgets and your transaction ledger

- Create a budget item in two steps: set its name, dates and amount or percentage, then choose what counts. Dates outside the period are disabled. Apply a category group, include or exclude budget items, and edit matching rules. An exact-match rule lets you pick a real imported description for the selected banks and category.
- Use **Budget Health** to see whether the period is over or under plan. Open an item to see its transactions, daily spend, breakdown and history. Recurring and system items are marked in the same list, and unallocated activity remains easy to find. Finalize from the budget summary.
- Search, filter and sort the ledger, including custom dates and accounts grouped by type. Set transaction names and descriptions, change categories, split a payment, and review override history. Browse bank and custom categories with illustrated icons; create category groups and manage future **Import rules** from Categories.
- Review built-in and personal **Transfer rules**, and choose which outgoing and incoming records match. For personal rules, choose whether they apply to existing transactions, future imports, or both.

### Accounts, pay, savings and reports

- Browse **Accounts** with provider logos, masked numbers and reported balances. View individual and combined **credit utilisation**, compare monthly values and update eligible targets. Statement history indicates which months have a retained PDF. **Loans & credit** shows supported imported debt and credit card figures; it is not a live balance.
- Browse **Payslips** by year and compare individual pay periods, salary increases and annual totals for the months imported. Open **Benefits** for petrol-card transactions, vehicle details, fuel and distance comparisons, all-time usage history, and supported company-limit tracking.
- In **Savings**, track eligible accounts, contributions, goals and monthly targets. In **Insights**, explore your net position, spending and cash flow. In **Reports** and **Documents**, review budget performance, open available PDFs and share or email eligible reports.
- **Uploads** shows one progress view per batch, with status and error details on the individual file cards. You can tell which records imported and which files need attention without opening a second screen.

### Chat, sign-in and control

- Use the dedicated **Chat** tab to ask Mashankura questions, attach supported images, dictate when enabled, follow record links, and review proposed changes. Manage tool permissions, approval behaviour, public web search, opening preferences and saved-chat retention in Settings.
- Use biometric sign-in on a supported device if you opt in. Choose an inactivity timeout and see why the app signed you out. After signing back in to the same account, the app restores the supported screen and tab you were using rather than sending you back to Home.
- Search Settings for appearance, security, financial preferences, reminders and report delivery. In **Profile**, update your name, manage sign-in and sign-out, or start account deletion with an explicit confirmation.

## Data and rollout considerations

- Balances and transactions reflect the latest records you import. ZakaInsights does not connect to a live banking feed or move money.
- A document password is required even when document storage is disabled. The app shows a notice when original files will be discarded after processing. Imported financial records remain available, and budget reports can still be generated and downloaded.
- The Android APK for this release is `ZakaInsights-v2.2.0-build.32.apk`. It was produced by Mobile CI; install it from the assets on this release page.

## Verification

- [API CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/50636505513) and [Web CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/50636505619) passed on commit [`51ea3a1`](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/commit/51ea3a1933ff026dc43c0459dfbbcee55558c9fd). The following production changes affected only Mobile and these release notes.
- [Mobile CI](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/actions/runs/50637494488) passed on commit [`efb29e2`](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/commit/efb29e2f3d979fe70a8dccfd1aa221f254b8e4dd), including Android build and APK publication. Only these release notes changed after that build.

## Related work

- [Budget loading across Web and Mobile (#512)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/512), [budgeting without a payslip (#583)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/583), and [Mobile budget item creation (#581)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/581).
- [Document retention controls (#538)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/538) and [Mobile session recovery (#542)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/542).
- [Mobile transfer rules (#579)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/579) and [category group details (#580)](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/580).
- Production promotion PRs [#584](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/584) and [#586](https://github.com/KwenaMashamaite/KMLabs-Zaka-Insights/pull/586).
