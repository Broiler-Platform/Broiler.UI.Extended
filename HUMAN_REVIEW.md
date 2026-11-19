# Broiler.UI.Extended Human Review

**Status:** PENDING

Broiler.UI.Extended contains extended document and code-editing controls
(`RichEdit`, `CodeEditor`, `FormatCodeView`), RTF clipboard integration, tests,
and samples. No attributable human approval of a current revision is recorded
here. This file must remain `PENDING` until a human reviewer selects a decision
and signs a review for an exact commit.

## Required review scope

- Architecture tests and dependency boundaries (`Broiler.UI`, `Broiler.Graphics`, `Broiler.Documents.*`).
- Text editing, IME, clipboard, RTF serialization, and Formatting Codes structured editing.
- Accessibility semantics, keyboard-only navigation, theme/contrast, and DPI behavior.
- Rendering/resource ownership and denial-of-service risks from large or adversarial documents.
- Package metadata, public API/XML documentation, dependencies, licenses, and static analysis.

## Human decision

The reviewer must identify the commit, commands/evidence, limitations, decision,
name, and date. AI tools may assemble evidence, but must not choose the decision,
sign the attestation, or change `PENDING` to an approval.
