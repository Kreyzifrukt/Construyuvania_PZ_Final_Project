# HelpDesk Lite Enhancements Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add audit history, optional deadlines, live statistics, ticket comments, CSV export, and retain the existing delete confirmation without disturbing the current main branch.

**Architecture:** Keep the current WinForms, service, repository, and JSON architecture. Store history entries, comments, and deadline on each Ticket; calculate statistics from current tickets; export through a small standard-library CSV service. Use the current Windows account name as the actor because the application has no authentication system.

**Tech Stack:** C#, .NET 10, Windows Forms, System.Text.Json, MSTest; no new packages.

**Spec:** `docs/superpowers/specs/2026-12-15-ticket-management-enhancements-design.md`

## Global Constraints

- Target framework remains `net10.0-windows`.
- Keep the entire user interface and user-facing messages in Ukrainian.
- Do not add external NuGet dependencies or a database.
- Preserve existing JSON data compatibility by making new properties nullable or initialized with safe defaults.
- Do not modify `main`; all work belongs on `feature/ticket-management-enhancements`.
- Keep code straightforward and explainable for a student project.

## Review Focus

- Existing JSON files without the new properties must still load.
- A resolved ticket with an old deadline must not count as overdue.
- Editing a ticket must not erase its history or comments.
- Returned ticket copies must not expose mutable nested collections.
- CSV values containing commas, quotes, semicolons, or line breaks must remain valid CSV.
- Empty comments and missing ticket IDs must be rejected clearly.

---

### Task 1: Extend ticket model and service behavior

**Files:**
- Create: `HelpDeskLite/Models/TicketHistoryEntry.cs`
- Create: `HelpDeskLite/Models/TicketComment.cs`
- Create: `HelpDeskLite/Models/TicketStatistics.cs`
- Modify: `HelpDeskLite/Models/Ticket.cs`
- Modify: `HelpDeskLite/Services/TicketService.cs`
- Test: `HelpDeskLite.Tests/TicketServiceTests.cs`

**Interfaces:**
- `Ticket.History: List<TicketHistoryEntry>`
- `Ticket.Comments: List<TicketComment>`
- `Ticket.Deadline: DateTime?`
- `TicketStatistics` exposes total, open, resolved, overdue, and low/medium/high priority counts.
- `TicketService.AddComment(Guid ticketId, string text)`
- `TicketService.GetStatistics()`

- [ ] Write tests for creation history, edit history preservation, status history, comments, deadline statistics, and deep-copy behavior.
- [ ] Verify expected test failures where execution is available.
- [ ] Implement the models and service behavior. Record the Windows account name as the actor.
- [ ] Run the complete test project where execution is available.

### Task 2: Add CSV export

**Files:**
- Create: `HelpDeskLite/Services/TicketCsvExporter.cs`
- Create: `HelpDeskLite.Tests/TicketCsvExporterTests.cs`

**Interfaces:**
- `TicketCsvExporter.Export(IEnumerable<Ticket> tickets, string filePath)`

- [ ] Test UTF-8 output and escaping of commas, quotes, and multiline values.
- [ ] Implement RFC-style quoted CSV fields using only the .NET standard library.
- [ ] Run the complete test project where execution is available.

### Task 3: Extend the ticket editor and details window

**Files:**
- Modify: `HelpDeskLite/Forms/TicketForm.cs`
- Create: `HelpDeskLite/Forms/TicketDetailsForm.cs`

- [ ] Add an optional date picker for the deadline.
- [ ] Add a details window showing chronological history and comments.
- [ ] Allow adding a comment from the details window.

### Task 4: Add overview, overdue highlighting, and export to the main window

**Files:**
- Modify: `HelpDeskLite/Forms/MainForm.cs`

- [ ] Add deadline to the ticket table and visually distinguish overdue unresolved tickets.
- [ ] Show total/open/resolved/overdue counts and priority distribution.
- [ ] Add CSV export using a save-file dialog.
- [ ] Add a button to open history and comments for the selected ticket.
- [ ] Keep and verify the existing delete confirmation.

### Task 5: Documentation and final verification

**Files:**
- Modify: `README.md`

- [ ] Document the new features and the CSV export.
- [ ] Review the complete branch diff against `main`.
- [ ] Run build and tests through available CI or a local .NET 10 Windows environment.
- [ ] Report any checks that could not be executed; do not claim unverified success.
