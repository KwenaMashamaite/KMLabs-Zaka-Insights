# Mobile screen header coverage (#368)

Verified against the Mobile navigation and screen components, including nested screens and conditional forms. Regular screens use `ScreenHeader` or the shared `ScreenHeading` block. Existing contextual metadata (for example statement months, providers and record names) is separate from the purpose sentence. Reused screen components are listed once per distinct header site.

## Ordinary screens

| Area | Source | Heading / context |
| --- | --- | --- |
| about | `src/features/about/presentation/AboutView.tsx` | About ZakaInsights |
| accounts | `src/features/accounts/presentation/AccountDetailView.tsx` | account?.name  /  /  'Account details' |
| accounts | `src/features/accounts/presentation/AccountStatementHistoryView.tsx` | Statement history |
| accounts | `src/features/accounts/presentation/AccountsPortfolioView.tsx` | Accounts |
| accounts | `src/features/accounts/presentation/CombinedCreditView.tsx` | Credit utilisation |
| accounts | `src/features/accounts/presentation/CreditUtilizationView.tsx` | Credit utilisation |
| auth | `src/features/auth/presentation/ProfileView.tsx` | Profile |
| auth | `src/features/auth/presentation/components/PasswordRecoveryHeader.tsx` | title |
| auth | `src/features/auth/presentation/components/VerificationHeader.tsx` | title |
| auth | `src/features/auth/presentation/screens/AccountDeletedView.tsx` | Account deleted |
| auth | `src/features/auth/presentation/screens/LoginView.tsx` | Sign in |
| auth | `src/features/auth/presentation/screens/RegisterView.tsx` | Create an account |
| auth | `src/features/auth/presentation/screens/WelcomeView.tsx` | Your money. Clearer. |
| benefits | `src/features/benefits/presentation/BenefitsView.tsx` | Benefits |
| benefits | `src/features/benefits/presentation/PetrolStatementView.tsx` | Petrol card |
| budgets | `src/features/budgets/presentation/BudgetItemDetailView.tsx` | item.name |
| budgets | `src/features/budgets/presentation/BudgetItemFormView.tsx` | title |
| budgets | `src/features/budgets/presentation/BudgetItemRelationshipsView.tsx` | Rules & relationships; title |
| budgets | `src/features/budgets/presentation/BudgetPeriodFormView.tsx` | Budget period; budget ? 'Edit budget period' : 'New budget period' |
| budgets | `src/features/budgets/presentation/BudgetRecurringHistoryView.tsx` | Spending history |
| budgets | `src/features/budgets/presentation/BudgetTransactionDetailView.tsx` | transaction.description  /  /  'Transaction' |
| budgets | `src/features/budgets/presentation/BudgetsOverviewView.tsx` | Budgets |
| budgets | `src/features/budgets/presentation/ManagedBudgetItemsView.tsx` | Managed budget items |
| chat | `src/features/chat/presentation/ReferencedTransactionsView.tsx` | Referenced transactions |
| chat | `src/features/chat/presentation/SavedConversationsView.tsx` | Saved conversations |
| documents | `src/features/documents/presentation/DocumentAccessView.tsx` | Documents |
| documents | `src/features/documents/presentation/DocumentLibraryView.tsx` | Documents |
| documents | `src/features/documents/presentation/ProtectedPdfView.tsx` | title |
| home | `src/features/home/presentation/HomeDashboardHeader.tsx` | Home |
| insights | `src/features/insights/presentation/InsightsBreakdownView.tsx` | selected ?? 'Category breakdown' |
| insights | `src/features/insights/presentation/InsightsOverviewView.tsx` | Insights |
| loans | `src/features/loans/presentation/LoanCreditCardsView.tsx` | Loans & credit |
| loans | `src/features/loans/presentation/LoansView.tsx` | Loans & credit |
| reports | `src/features/reports/presentation/BudgetReportHistoryView.tsx` | Budget history |
| reports | `src/features/reports/presentation/BudgetReportSnapshotView.tsx` | Budget reports |
| salary | `src/features/salary/presentation/SalaryAnnualView.tsx` | Annual salary |
| salary | `src/features/salary/presentation/SalaryDocumentView.tsx` | Payslip PDF |
| salary | `src/features/salary/presentation/SalaryHistoryView.tsx` | increasing ? 'Salary increase' : 'Salary history' |
| salary | `src/features/salary/presentation/SalaryPayslipDetailsView.tsx` | title |
| salary | `src/features/salary/presentation/SalaryPayslipsView.tsx` | Salary |
| savings | `src/features/savings/presentation/SavingsBalanceBreakdownView.tsx` | Balance breakdown |
| savings | `src/features/savings/presentation/SavingsContributionsView.tsx` | Contributions |
| savings | `src/features/savings/presentation/SavingsGoalForm.tsx` | goal ? 'Edit savings goal' : 'New savings goal' |
| savings | `src/features/savings/presentation/SavingsGoalsView.tsx` | Savings goals; goal?.name ?? 'Savings goal' |
| savings | `src/features/savings/presentation/SavingsView.tsx` | Savings |
| settings | `src/features/settings/presentation/AgentToolPermissionsView.tsx` | Chat tool permissions |
| settings | `src/features/settings/presentation/DocumentSecurityView.tsx` | Document security |
| settings | `src/features/settings/presentation/PersonalAccessTokensView.tsx` | creating ? 'Create access token' : inspecting !== undefined ? 'Access token details' : 'API access' |
| settings | `src/features/settings/presentation/SettingsEditor.tsx` | definition.title |
| settings | `src/features/settings/presentation/SettingsWorkspace.tsx` | Settings; section?.title ?? 'Settings'; Appearance |
| transactions | `src/features/transactions/presentation/components/SplitLineEditor.tsx` | Edit split line |
| transactions | `src/features/transactions/presentation/components/TransactionScreenLayout.tsx` | title |
| transactions | `src/features/transactions/presentation/screens/CategoryBreakdownView.tsx` | category |
| transactions | `src/features/transactions/presentation/screens/ChangeTransactionCategoryView.tsx` | Change category |
| transactions | `src/features/transactions/presentation/screens/DerivedCategoriesView.tsx` | Categories |
| transactions | `src/features/transactions/presentation/screens/EditTransactionDescriptionView.tsx` | Edit description |
| transactions | `src/features/transactions/presentation/screens/EditTransactionNameView.tsx` | transaction.nameOverride ? 'Edit transaction name' : 'Name transaction' |
| transactions | `src/features/transactions/presentation/screens/FutureOverrideDetailView.tsx` | Future override |
| transactions | `src/features/transactions/presentation/screens/FutureOverridesView.tsx` | Future overrides |
| transactions | `src/features/transactions/presentation/screens/GroupingCategoryDetailView.tsx` | category?.name ?? 'Grouping category' |
| transactions | `src/features/transactions/presentation/screens/OverrideHistoryView.tsx` | Override history |
| transactions | `src/features/transactions/presentation/screens/PersonalTransferForm.tsx` | step === 2 ? 'Transfer examples' : rule ? 'Edit transfer rule' : 'Add transfer rule' |
| transactions | `src/features/transactions/presentation/screens/SplitTransactionView.tsx` | title |
| transactions | `src/features/transactions/presentation/screens/TransactionCategoriesView.tsx` | Categories |
| transactions | `src/features/transactions/presentation/screens/TransactionDetailsView.tsx` | Transaction details |
| transactions | `src/features/transactions/presentation/screens/TransactionFiltersView.tsx` | title |
| transactions | `src/features/transactions/presentation/screens/TransactionLabelsView.tsx` | Transaction labels |
| transactions | `src/features/transactions/presentation/screens/TransactionLedgerSummaryView.tsx` | Transaction insights; Summary |
| transactions | `src/features/transactions/presentation/screens/TransactionNamesView.tsx` | Transaction names |
| transactions | `src/features/transactions/presentation/screens/TransactionsLedgerView.tsx` | Transactions |
| transactions | `src/features/transactions/presentation/screens/TransferRulesView.tsx` | Transfers; rule.name |
| uploads | `src/features/uploads/presentation/UploadsView.tsx` | title; Import results; Uploads |

## Shared and special paths
- **Authentication:** Login and registration use the shared heading below the unchanged brand/back row; Forgot password, Reset code sent, Reset password/confirmation, Verify email and Verify sign-in use it through the password and verification headers. Welcome keeps its artwork, brand and actions and uses the same text hierarchy. Account deletion has its own regular completion heading.
- **Home:** the brand/profile row remains distinct above the Home title and description. No greeting was added, and quick actions, balance and activity content are untouched.
- **Chat:** the conversation itself uses `ChatTopBar` for the current title, New chat and Saved chats only. Saved conversations and linked-transaction drill-downs are ordinary pages.
- **Protected documents:** both statement and document-library PDF routes use the single protected PDF header with context from their callers. Payslips retain their PDF heading.
- **Transactions:** the older, currently unused `TransactionScreenLayout` delegates its heading to `ScreenHeader` as well. The current ledger keeps the existing shared Filters, Summary and Transaction names action row.
- **Exclusions:** branded splash, onboarding slides, native biometric transitions, startup error surfaces, More menu, confirmations, bottom sheets, overlays, cards and section headings keep their intended purpose-specific layout. They are not ordinary page descriptions.

## Owner device checks

In both themes, verify Home, Transactions, a budget in create/edit/finalized states, a nested account or PDF, Settings and sign-in. Check the header at narrow and large font sizes, including long record names and actions, while navigating back and pulling to refresh. Open a long-named Chat conversation and use the history and new-chat controls. Check cold-loading, empty, and failure views still present their existing content beneath the header. Automated source checks and Android export do not replace this device review.
