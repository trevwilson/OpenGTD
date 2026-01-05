# IrDatePicker Design

**Issue:** GTDApp-hzf
**Date:** 2026-01-04
**Status:** Approved

## Overview

A unified date selection component combining quick preset selection with full calendar picking. Replaces all existing date pickers in the app (IrInlineDate, IrRichSelect with DateOption, plain date inputs).

Design inspired by Element Plus date picker with quick options.

## Component API

```csharp
<IrDatePicker
    @bind-Value="_dueDate"
    Label="Due"
    DisplayMode="DisplayMode.Input"
    Presets="[DatePreset.Today(), DatePreset.Tomorrow()]"
    Placeholder="Select date..."
    ReadOnly="false" />
```

**Parameters:**
- `Value` (DateTime?) — Two-way bound date value
- `ValueChanged` (EventCallback<DateTime?>) — Change notification
- `Label` (string?) — Optional label prefix ("Due", "Start", etc.)
- `DisplayMode` (enum: Input, Tag) — Collapsed state rendering. Default: Input
- `Presets` (List<DatePreset>?) — Custom presets, or null for universal defaults
- `Placeholder` (string) — Empty state text. Default: "Select date..."
- `ReadOnly` (bool) — Disables editing

## DatePreset Record

```csharp
public record DatePreset(string Label, Func<DateTime> DateFactory)
{
    public static DatePreset Today() => new("Today", () => DateTime.Today);
    public static DatePreset Tomorrow() => new("Tomorrow", () => DateTime.Today.AddDays(1));
    public static DatePreset NextMonday() => new("Next Monday", () => GetNextWeekday(DayOfWeek.Monday));
    public static DatePreset EndOfWeek() => new("End of week", () => GetEndOfWeek());
    public static DatePreset DaysFromNow(int days, string? label = null)
        => new(label ?? $"In {days} days", () => DateTime.Today.AddDays(days));
    public static DatePreset WeeksFromNow(int weeks, string? label = null)
        => new(label ?? $"In {weeks} week{(weeks == 1 ? "" : "s")}", () => DateTime.Today.AddDays(weeks * 7));
    public static DatePreset MonthsFromNow(int months, string? label = null)
        => new(label ?? $"In {months} month{(months == 1 ? "" : "s")}", () => DateTime.Today.AddMonths(months));
    public static DatePreset StartOfNextMonth()
        => new("Start of next month", () => new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(1));
}
```

**Universal defaults** (when no Presets provided):
- Today, Tomorrow, Next Monday, +1 week, +1 month

## Picker Panel Layout

```
┌─────────────────────────────────────┐
│ [Search or type date...        ] × │  ← Input + clear button
├─────────────────────────────────────┤
│ Today   Tomorrow   Next Mon   +1 wk │  ← Preset chips (filterable)
├─────────────────────────────────────┤
│      ◀  January 2026  ▶             │  ← Calendar header (clickable)
│  Su  Mo  Tu  We  Th  Fr  Sa         │
│              1   2   3   4          │
│   5   6   7   8   9  10  11         │
│  12  13  14  15  16  17  18         │
│  19  20  21  22  23  24  25         │
│  26  27  28  29  30  31             │
└─────────────────────────────────────┘
```

**Zone 1 - Input:**
- Auto-focused when panel opens
- Typing filters presets AND parses as date
- Clear button (×) visible when value exists

**Zone 2 - Presets:**
- Horizontal chip/pill layout, wrapping if needed
- Filtered by input text (case-insensitive substring)
- Hidden when input parses as valid date
- Click selects and closes panel

**Zone 3 - Calendar:**
- Standard month grid
- Arrow buttons for prev/next month
- Click header opens month/year selector
- Selected date highlighted, today indicated subtly
- Click date selects and closes panel

## Month/Year Selector

When clicking the calendar header:

```
┌─────────────────────────────────────┐
│        ◀  [2026 ▼]  ▶               │  ← Year with arrows/dropdown
│                                     │
│   Jan   Feb   Mar   Apr             │  ← Month grid
│   May   Jun   Jul   Aug             │
│   Sep   Oct   Nov   Dec             │
└─────────────────────────────────────┘
```

- Click month returns to day view for that month
- Year arrows or dropdown for year navigation
- Escape returns to day view

## Keyboard Interaction

| Key | Action |
|-----|--------|
| Typing | Filters presets; if date pattern, highlights in calendar |
| ↑ ↓ | Navigate presets |
| ← → | Navigate days in calendar |
| Enter | Confirm selection, close panel |
| Escape | Close without changing |
| Backspace (empty) | Clear value, close |
| Tab | Move focus between zones |

## Date Parsing

Flexible US-style (month/day) parsing:
- `1/15`, `01/15` — January 15, current/next year
- `1-15` — Dash separator
- `1/15/26`, `1/15/2026` — Explicit year
- `2026-01-15` — ISO format
- `Jan 15`, `January 15` — Month name
- `15 Jan` — Day-first with month name

Past dates without year roll forward to next occurrence.

## Display Modes

**Input Mode (default):**
```
┌─────────────────────────────┐
│ Due: Tomorrow           ▼  │
└─────────────────────────────┘
```

**Tag Mode:**
```
[Due: Tomorrow ×]
```

**Smart date formatting:**
- "Today", "Tomorrow", "Yesterday"
- Day name for next 7 days
- "Jan 15" for same year
- "Jan 15, 2027" for different year

## Files

```
src/GTDApp/Web/Components/IR/
├── IrDatePicker.razor
├── IrDatePicker.razor.cs
├── DatePreset.cs
└── DateParser.cs
```

## Migration

1. Build IrDatePicker
2. Replace IrRichSelect<DateOption> on ProcessPage (5 instances)
3. Replace IrInlineDate on ProjectDetailPage (3 instances)
4. Replace <input type="date"> in modals
5. Remove DateOption record and IrInlineDate files
6. Update tests

## Out of Scope

- Date range picking
- Time selection
- Disabled dates / min/max constraints
