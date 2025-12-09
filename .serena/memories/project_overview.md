# GTD App - Project Overview

## Purpose
A personal Getting Things Done (GTD) to-do application following David Allen's methodology.

## Core Features

### 1. Universal Inbox
- Quick capture from multiple sources (text, file references, URLs)
- Future: IMAP email integration
- Attachments stored as **references by default** (not copies) to maintain single source of truth

### 2. Processing Workflow (GTD Decision Tree)
- Process inbox items one at a time
- Outcomes: ActionItem, Project, Someday/Maybe, Reference, Delete
- Assign contexts, priorities, due dates, energy levels, time estimates

### 3. Filtered Task Views
- Next Actions view (context-aware, respects prerequisites and start dates)
- Filter by: context, status, priority, energy level, estimated time
- Project-based views

## Key Domain Concepts

### ActionItem Properties
- `IsNextAction` - Marked as next action for its project
- `ContextId` - Where/how task can be done (@computer, @phone, etc.)
- `EnergyLevel` - Low/Medium/High for "I'm tired" filtering
- `EstimatedMinutes` - For "I have 15 minutes" filtering
- `StartDate` - Task not available until this date
- `DueDate` - Soft target
- `Deadline` - Hard deadline
- `Prerequisites[]` - Tasks that must complete first

### Default Contexts
@computer, @phone, @errands, @home, @office, @anywhere

## Future Considerations
- Multi-user support (UserId fields are nullable, reserved for future)
- IMAP email integration (ExternalId/ExternalSource fields ready)
- Database migration (SQLite now, abstracted for future swap)
