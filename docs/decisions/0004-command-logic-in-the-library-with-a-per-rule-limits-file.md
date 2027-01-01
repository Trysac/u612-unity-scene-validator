# Command logic in the library with a per-rule limits file

Status: accepted (generated, then corrected in review)

## Context

The validator needs a console command that writes a tool-report.v1 report, and a single GUID index over Assets, Packages and Library/PackageCache so that scripts of packages are not reported as unknown. cli/Program.cs must stay thin and the library must compile for netstandard2.1 and net10.0.

## Decision

Put the command logic in ToolRunner (src/) and keep cli/Program.cs as a call to it. ProjectIndex builds one GUID set from the three folders, plus the packages that Packages/manifest.json links with `file:`, and lists the folders that do not exist, which become info findings. The limits file is a flat JSON object of maximum counts per rule; a rule missing from it gives a no-limit error finding, and findings within a limit are kept as info findings so the report never hides them. A scene outside the project is named by its file name, because the report may be published and a full path exposes the local folder. The report is written with Utf8JsonWriter and checked by tests against the C5 schema file. Usage and configuration errors exit 2 without writing a report.

## Consequences

The command is testable without a process and one test launches the real command. Library consumers can reuse the index and the report writer. The limits file format is an assumption recorded in docs/ARCHITECTURE.md and can change without touching the rules. A small layer reader duplicates part of the existing tag manager reader.
