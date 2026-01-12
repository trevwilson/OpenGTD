/**
 * Convenience exports for API types.
 * Re-exports schema types from the generated OpenAPI types.
 */
export type { paths, operations, components } from './api-types';

// Schema type aliases for easier imports
import type { components } from './api-types';

// Core entities
export type ActionItem = components['schemas']['ActionItem'];
export type ActionItemStatus = components['schemas']['ActionItemStatus'];
export type Project = components['schemas']['Project'];
export type ProjectStatus = components['schemas']['ProjectStatus'];
export type Context = components['schemas']['Context'];
export type InboxItem = components['schemas']['InboxItem'];
export type InboxItemType = components['schemas']['InboxItemType'];
export type ReferenceItem = components['schemas']['ReferenceItem'];
export type SomedayMaybeItem = components['schemas']['SomedayMaybeItem'];
export type BaseEntity = components['schemas']['BaseEntity'];

// Enums
export type Priority = components['schemas']['Priority'];
export type EnergyLevel = components['schemas']['EnergyLevel'];
export type ProcessingDestination = components['schemas']['ProcessingDestination'];

// DTOs
export type ConvertSomedayMaybeToActionDto = components['schemas']['ConvertSomedayMaybeToActionDto'];
export type CreateAttachmentFromSyncDto = components['schemas']['CreateAttachmentFromSyncDto'];
export type UpdateAttachmentFromSyncDto = components['schemas']['UpdateAttachmentFromSyncDto'];
