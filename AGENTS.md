# Repository Instructions

## Frontend design and interaction

These instructions apply to every frontend change in the application. ZakaInsights is a financial application, so the UI must feel structured, calm, trustworthy and efficient rather than decorative or marketing-led.

### Visual style

- Preserve the existing dark, high-contrast application aesthetic. Use the established colours, borders, typography, spacing, shadows and button styles already present in the app.
- Keep layouts clean and information-dense, but never cramped. Important content must have enough breathing room, predictable alignment and clear hierarchy.
- Do not introduce one-off palettes, decorative gradients, oversized marketing sections, visual gimmicks or unrelated styling systems.
- Use existing icon patterns and the configured icon library. Prefer icons for compact actions, category and budget markers, and familiar controls.
- Icons must support the content without taking centre stage. They should be visible, consistently sized and aligned, especially in list cards.
- Keep labels, badges and pills small when they are metadata. Recurring, system budget, override and similar markers must not dominate the row.
- Use customer-facing wording only. Do not expose implementation terms, agent context, developer-only explanations or backend concepts unless they are already product language.

### Layout and responsiveness

- Use existing page, panel, list, card, table, dialog and form patterns before creating new ones.
- Do not create horizontal page scrolling. Tables, panels and lists must fit their container or use an intentional internal scroll area.
- Fixed-width or dense views must define stable columns, wrapping and overflow behaviour so long names, dates, amounts and descriptions do not break the layout.
- List cards must keep a consistent height and alignment regardless of name length, marker presence or icon choice.
- Secondary controls such as search boxes must be compact and visually subordinate. Primary actions such as add buttons must keep their established size and prominence.
- Avoid placing cards inside cards unless the existing design already does so for that exact component type.
- Keep action buttons in predictable positions. Do not move unrelated controls while fixing a local layout issue.
- Text must not overlap, clip, wrap one letter per line, or push neighbouring content out of its panel.

### Dialogs, forms and scroll areas

- Dialog headers must stay fixed and must not scroll with the body. Dialog footers with save, cancel or submit actions must also stay fixed.
- Only the dialog body content should scroll. Use bounded, vertical scroll areas for long rules, categories, budgets and icon lists.
- Add and edit flows that contain multiple decisions should use a modal dialog instead of expanding inline in a table row.
- Group only related fields together. For example, a description match type and its text belong together; unrelated selectors should not be visually grouped just to fill a row.
- Icon pickers must be searchable, scrollable and compact. If no icon matches the search, show a short empty-state message without collapsing the picker.
- Dropdowns with many options must include search where appropriate and must use a bounded scroll area with sticky actions when needed.
- Preserve default behaviours unless the task explicitly changes them. If a new option is added, the existing default action must remain the default.

### Tables and financial data

- Tables must be easy to scan. Keep headers aligned with data, numeric values right-aligned where appropriate, and totals visibly connected to their columns.
- Balance columns should only display when they make financial sense for the selected context.
- Dates, providers, account numbers, descriptions, categories, in, out, fees and balances must not leak outside the table or force horizontal page scrolling.
- Row highlights must be subtle, consistent and meaningful. Different transaction states must use distinguishable colours that still fit the app aesthetic.
- Sorting should operate on the currently loaded data unless the user explicitly asks for a data refresh.
- Empty states should explain the absence of data briefly and professionally.

### Feedback and loading states

- Any backend request that can take noticeable time must show feedback. Use page or panel loading states for main data loads and button-level loading states for small submissions.
- Disable duplicate submissions while a save, delete, import, resend or verification action is in progress.
- Success and error messages must be specific, customer-facing and actionable. Do not use vague fallback wording when the application knows the actual outcome.

### Scope and verification

- Keep frontend changes scoped to the requested view or component. Do not restyle unrelated pages or controls while fixing a specific issue.
- Compare related views before changing shared components. Categories and budgets should use the same patterns where the product behaviour is equivalent.
- Verify the affected UI at the widths and states that matter for the change, including long names, empty states, many rows, selected rows and scroll boundaries.
- Before finishing a visual fix, check that no horizontal page scroll was introduced and that all fixed headers, scroll areas and footers behave correctly.

## PDF document parsing

These instructions apply to every PDF parsed or imported by the application. They are not specific to any one provider, bank statement, payslip or document type.

### Implementation and architecture

- Keep PDF parsing behind provider-specific importer abstractions. Application services, controllers and UI code must depend on importer interfaces and document models, not concrete parser implementations.
- Add new provider or document-type support by extending the importer architecture. Do not overload an existing provider parser with unrelated document assumptions.
- Derive parsing rules from actual provider PDF samples and the text extracted from those PDFs. Do not invent transaction prefixes, category names, section names, account types or document fields that are not present in the supplied documents.
- Keep parsed data strongly typed as early as possible. Monetary values, dates, account numbers, document periods and item types must not remain as loosely coupled strings beyond the parser boundary.
- Use enums for closed application concepts such as account type, statement type, item type or import source, and persist those enum-backed concepts consistently with the existing data model.
- Keep parser code focused on extraction and mapping. Duplicate detection, account lookup, replacement rules and persistence orchestration belong in the importer or application layer according to the existing architecture.
- Keep code documentation consistent with the surrounding project. Fully document new parser interfaces, provider implementations, records and members where the existing architecture requires XML documentation.

### Parsing accuracy

- Treat the rendered PDF and the extracted text as separate evidence. Use extracted text to understand token order and rendered pages to confirm visual columns, multiline rows, section boundaries and values.
- Multiline rows must be handled intentionally. A line break inside a date, type, description, category or amount must not cause adjacent columns to be merged into the wrong field.
- Optional fields must remain optional. Do not fail an import or misclassify a row because a provider leaves a valid field blank.
- Do not rely on broad keyword guessing when a document has fixed tables or sections. Prefer section-aware and column-aware parsing that matches the provider's actual layout.
- Parse dates with the provider's real month names and abbreviations, including variants such as `Sep` and `Sept`, and store dates in the application's expected kind and format.
- Preserve provider wording for user-facing recognition errors. If a document is not an official or recognised provider document, return the same style of error used by the existing importer for that document category.
- When the provider supplies document totals, reconcile parsed line items against those totals before considering the parser accurate.

### Required verification workflow

1. Use representative real PDFs for the affected provider and document type, including edge cases such as multiline rows, optional fields, custom date ranges and bonus or fee sections when applicable.
2. Extract text from the PDF and inspect the relevant raw lines before changing parser logic.
3. Render the relevant PDF pages to images when column placement, row wrapping or section boundaries affect parsing.
4. Verify that parsed fields match the visible PDF values for account identifiers, periods, dates, descriptions, types, categories, amounts, totals and provider-specific sections.
5. Confirm that existing provider documents still parse as before unless the user explicitly requested a behavior change.
6. Build the affected projects and run focused parser tests when the user allows testing. If the user explicitly says not to test or build, make only the requested code changes and state that verification was skipped.

## PDF document generation

These instructions apply to every PDF generated by the application. They are not specific to any one report or document type.

### Implementation and architecture

- Use QuestPDF for application PDF generation. Do not introduce a second PDF layout library unless the user explicitly requires it.
- Keep document generation behind a reusable application service and interface. Controllers, UI components, scheduled jobs and email delivery must call the same generation abstraction.
- Keep data retrieval and calculations separate from layout composition. Build a strongly typed, already-calculated document model before composing pages.
- Reuse shared page, header, footer, chart, table, typography and formatting components. Do not duplicate Standard, Advanced, preview, download, manual-email or scheduled-email layouts.
- Generate documents on demand unless persistent storage is explicitly required.
- Pass `CancellationToken` through data loading, optional analysis and generation work. User-initiated cancellation is an expected outcome and must not be reported as an application error.
- Keep code documentation consistent with the surrounding project. Fully document classes, records, interfaces, members and parameters where the existing architecture requires XML documentation, including internal abstractions.

### Content and calculations

- A displayed total and every value derived from it must use the same source of truth. Calculate totals, variances, percentages and aggregates once in the typed document model and reuse those values everywhere.
- Reconcile summary cards, charts, tables, narratives and detail sections before considering the document complete.
- Format values only at the rendering boundary. Keep monetary values, dates and percentages strongly typed during calculation.
- Use the application's established culture, currency, date and number formats. Round percentages for display; never expose raw floating-point precision.
- Only include customer-facing content. Do not expose implementation notes, generation timestamps, agent instructions, development context, raw model output or placeholder text unless the product requirement explicitly calls for it.
- When AI-authored content is required, provide the agent with already-calculated structured data and a section-specific purpose. Validate and deserialize the response into strongly typed content before rendering it. Never render raw agent output.

### Template fidelity

- When a reference PDF is supplied, treat it as the visual specification. Match its page size, margins, typography, colours, spacing, hierarchy, borders, icons, charts, tables, headers, footers and page numbering.
- Use separate image assets for distinct logos and icons. Embed assets at suitable resolution and preserve their aspect ratios.
- Charts must include every visual element present in the reference, including axes, baselines, ticks, labels, legends, data labels and empty-state treatment.
- Preserve hierarchy in tables. Parent and child rows must remain visually distinguishable using the reference's backgrounds, weight, indentation and graphical nesting markers.
- Design for real and worst-case content lengths. Prevent blank pages, clipped text, overlaps, orphaned headings, broken rows and unintended section duplication.

### Required verification workflow

1. Build the affected projects and resolve all compilation errors and relevant warnings.
2. Generate the latest PDF through the existing application generation path using representative application data. Do not add a throwaway executable or test harness unless the user explicitly requests one.
3. Store temporary verification artifacts under `tmp/pdfs/`.
4. Inspect PDF metadata and extracted text for page count, missing sections, duplicated content and malformed values. Text extraction is a structural check, not proof of visual correctness.
5. Render every page of the generated PDF to PNG, preferably with Poppler `pdftoppm`.
6. Visually inspect every rendered page. When a reference exists, render it at the same resolution and compare corresponding pages side by side.
7. Verify at minimum:
   - page size, margins, headers, footers and page numbering;
   - font hierarchy, colours, spacing, borders and alignment;
   - arithmetic consistency across cards, charts, tables and narratives;
   - chart axes, labels, legends, scaling and plotted values;
   - table hierarchy, wrapping, pagination and totals;
   - image sharpness and correct icon or logo usage;
   - absence of blank pages, overflow, clipping, overlap, placeholders and raw internal content.
8. Repeat generation, rendering and inspection after every meaningful layout or data change.
9. Do not state that a generated document matches a template or is correct unless the latest generated output has been rendered and visually inspected.

### Delivery and security

- Preview, download, manual email and automated delivery must use the same generated document bytes for the selected document type.
- Apply password protection only after the document content has been generated, using the user's configured document password and the project's established encryption settings.
- Never log, embed or expose document passwords.
- Filenames and email copy must clearly identify the customer-facing document type when multiple variants exist.
