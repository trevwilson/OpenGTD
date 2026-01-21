// Generated from C# enums

export enum Priority {
  None = 0,
  Low = 1,
  Normal = 2,
  High = 3,
  Urgent = 4,
}

export enum ActionItemStatus {
  Active = 0,
  Waiting = 1,
  Completed = 2,
  Cancelled = 3,
}

export enum EnergyLevel {
  Low = 1,
  Medium = 2,
  High = 3,
}

export enum ProjectStatus {
  Active = 0,
  OnHold = 1,
  Completed = 2,
  Cancelled = 3,
}

export enum InboxItemType {
  Note = 0,
  FileReference = 1,
  Link = 2,
  Email = 3,
}

export enum ProcessingDestination {
  Action = 1,
  Project = 2,
  Delegate = 3,
  Reference = 4,
  SomedayMaybe = 5,
  Trash = 6,
}

// Recurrence types
export enum RecurrenceType {
  Fixed = 0,
  Relative = 1,
}

export enum RecurrenceFrequency {
  Daily = 0,
  Weekly = 1,
  Monthly = 2,
  Yearly = 3,
}

export enum DaysOfWeek {
  None = 0,
  Sunday = 1,
  Monday = 2,
  Tuesday = 4,
  Wednesday = 8,
  Thursday = 16,
  Friday = 32,
  Saturday = 64,
  Weekdays = 62, // Mon-Fri
  Weekends = 65, // Sat-Sun
  All = 127,
}

export enum IntervalUnit {
  Days = 0,
  Weeks = 1,
  Months = 2,
}
