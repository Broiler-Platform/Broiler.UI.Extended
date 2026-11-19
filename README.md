# Broiler.UI.Extended

[![License: Apache 2.0](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)

Broiler.UI.Extended provides complex, document- and code-oriented controls for the Broiler retained-mode UI framework (`RichEdit`, `CodeEditor`, `FormatCodeView`), built on top of `Broiler.UI` (Core) and `Broiler.UI.Standard`.

## Packages

7 packages targeting `net10.0`:

| Control / Integration | Contract Package | Standard Implementation |
| --- | --- | --- |
| Rich Text Editor | `Broiler.UI.RichEdit` | `Broiler.UI.RichEdit.Standard` |
| Source Code Editor | `Broiler.UI.CodeEditor` | `Broiler.UI.CodeEditor.Standard` |
| Formatting Codes View | `Broiler.UI.FormatCodeView` | `Broiler.UI.FormatCodeView.Standard` |
| RichEdit RTF Clipboard Integration | `Broiler.UI.RichEdit.Rtf` | — |

### Dependency Direction

```text
Broiler.UI.<Control>.Standard -> Broiler.UI.<Control> -> Broiler.UI -> Broiler.Graphics
                              -> Broiler.UI.Standard -> Broiler.UI
```

`Broiler.UI.RichEdit` depends on `Broiler.Documents.Model`; `Broiler.UI.RichEdit.Rtf` adds RTF clipboard support via `Broiler.Documents.Rtf`; `Broiler.UI.FormatCodeView` depends on `Broiler.Documents.FormatCodes`.

## Repository Layout

```text
src/Abstractions/Text/              Contract assemblies (RichEdit, CodeEditor, FormatCodeView)
src/Implementations/Standard/Text/  Standard control implementations
src/Integrations/RichEdit/          Optional integrations (Broiler.UI.RichEdit.Rtf)
src/tests/Text/                     xUnit suites including architecture boundary tests
src/samples/RichEdit.Win32/         Standalone Win32 RichEdit demo host
eng/                                Vendored packaging metadata and icons
Broiler.UI.Extended.slnx            Solution over all Extended libraries, tests, and samples
```

## Building and Testing

Build and run all tests with the .NET 10 SDK (expects sibling `../Broiler.UI` checkout):

```bash
dotnet build Broiler.UI.Extended.slnx -c Debug
dotnet test Broiler.UI.Extended.slnx -c Debug
```

Run the Win32 RichEdit sample host:

```bash
dotnet run --project src/samples/RichEdit.Win32/Broiler.UI.RichEdit.Win32.Demo -c Debug-Windows
```

## Human Review

See [HUMAN_REVIEW.md](HUMAN_REVIEW.md) for current human-review status (`PENDING`).

## License

Broiler.UI.Extended is licensed under the [Apache License 2.0](LICENSE).
