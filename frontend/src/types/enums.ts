// Generated from C# enums

/** Priority levels for actions and projects. */
export enum Priority {
  /** No priority set. */
  None = 0,
  /** Low priority - do when convenient. */
  Low = 1,
  /** Normal priority - default level. */
  Normal = 2,
  /** High priority - should be done soon. */
  High = 3,
  /** Urgent - needs immediate attention. */
  Urgent = 4,
}

/** Status of an action item in the GTD workflow. */
export enum ActionItemStatus {
  /** Action is active and can be worked on. */
  Active = 0,
  /** Waiting for external input or dependency. */
  Waiting = 1,
  /** Action has been completed. */
  Completed = 2,
  /** Action was cancelled without completion. */
  Cancelled = 3,
}

/** Energy level required to complete a task. */
export enum EnergyLevel {
  /** Low energy - can do when tired. */
  Low = 1,
  /** Medium energy - typical task. */
  Medium = 2,
  /** High energy - requires focus and alertness. */
  High = 3,
}

/** Status of a project. */
export enum ProjectStatus {
  /** Project is actively being worked on. */
  Active = 0,
  /** Project is temporarily paused. */
  OnHold = 1,
  /** Project has been completed. */
  Completed = 2,
  /** Project was cancelled. */
  Cancelled = 3,
}

/** Type of item captured in the inbox. */
export enum InboxItemType {
  /** Free-form text note. */
  Note = 0,
  /** Reference to a file. */
  FileReference = 1,
  /** Web link or URL. */
  Link = 2,
  /** Email or message. */
  Email = 3,
}

/** Where an inbox item can be processed to in the GTD workflow. */
export enum ProcessingDestination {
  /** Convert to an action item. */
  Action = 1,
  /** Convert to a project. */
  Project = 2,
  /** Delegate to someone else. */
  Delegate = 3,
  /** Store as reference material. */
  Reference = 4,
  /** Move to someday/maybe list. */
  SomedayMaybe = 5,
  /** Delete - not actionable. */
  Trash = 6,
}

/** Type of recurrence pattern. */
export enum RecurrenceType {
  /** Fixed schedule (e.g., every Monday at 9am). */
  Fixed = 0,
  /** Relative to completion (e.g., 3 days after completing previous). */
  Relative = 1,
}

/** Frequency for fixed recurrence patterns. */
export enum RecurrenceFrequency {
  /** Repeats daily. */
  Daily = 0,
  /** Repeats weekly. */
  Weekly = 1,
  /** Repeats monthly. */
  Monthly = 2,
  /** Repeats yearly. */
  Yearly = 3,
}

/** Days of the week (bit flags for multiple days). */
export enum DaysOfWeek {
  /** No days selected. */
  None = 0,
  /** Sunday. */
  Sunday = 1,
  /** Monday. */
  Monday = 2,
  /** Tuesday. */
  Tuesday = 4,
  /** Wednesday. */
  Wednesday = 8,
  /** Thursday. */
  Thursday = 16,
  /** Friday. */
  Friday = 32,
  /** Saturday. */
  Saturday = 64,
  /** Monday through Friday. */
  Weekdays = 62,
  /** Saturday and Sunday. */
  Weekends = 65,
  /** All days of the week. */
  All = 127,
}

/** Unit for relative recurrence intervals. */
export enum IntervalUnit {
  /** Interval measured in days. */
  Days = 0,
  /** Interval measured in weeks. */
  Weeks = 1,
  /** Interval measured in months. */
  Months = 2,
}
