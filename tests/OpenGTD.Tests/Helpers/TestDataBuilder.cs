using OpenGTD.Features.Actions;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Processing;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Recurrence;
using OpenGTD.Features.Reference;
using OpenGTD.Shared;
using Context = OpenGTD.Features.Contexts.Context;

namespace OpenGTD.Tests.Helpers;

/// <summary>
/// Builder class for creating test data.
/// </summary>
public static class TestDataBuilder
{
    /// <summary>
    /// Creates a test inbox item.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// All inbox items are unprocessed - processed items are deleted.
    /// </summary>
    public static InboxItem CreateInboxItem(
        string title = "Test Inbox Item",
        string? description = null)
    {
        return new InboxItem
        {
            Title = title,
            Description = description,
            Type = InboxItemType.Note,
            CapturedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test ConvertToActionDto.
    /// </summary>
    public static ConvertToActionDto CreateConvertToActionDto(
        Guid inboxItemId,
        string title = "Test Action",
        Guid? contextId = null)
    {
        return new ConvertToActionDto
        {
            InboxItemId = inboxItemId,
            Title = title,
            Description = "Test description",
            ContextId = contextId,
            IsNextAction = true,
            Priority = Priority.Normal
        };
    }

    /// <summary>
    /// Creates a test ConvertToProjectDto.
    /// </summary>
    public static ConvertToProjectDto CreateConvertToProjectDto(
        Guid inboxItemId,
        string projectTitle = "Test Project")
    {
        return new ConvertToProjectDto
        {
            InboxItemId = inboxItemId,
            ProjectTitle = projectTitle,
            ProjectDescription = "Test project description",
            ProjectPriority = Priority.Normal
        };
    }

    /// <summary>
    /// Creates a test context.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static Context CreateContext(
        string name = "@computer",
        bool isActive = true,
        int sortOrder = 1)
    {
        return new Context
        {
            Name = name,
            IsActive = isActive,
            SortOrder = sortOrder
        };
    }

    /// <summary>
    /// Creates a test ConvertToSomedayMaybeDto.
    /// </summary>
    public static ConvertToSomedayMaybeDto CreateConvertToSomedayMaybeDto(
        Guid inboxItemId,
        string title = "Someday Item",
        string? category = null)
    {
        return new ConvertToSomedayMaybeDto
        {
            InboxItemId = inboxItemId,
            Title = title,
            Description = "Test description",
            Category = category
        };
    }

    /// <summary>
    /// Creates a test ConvertToReferenceDto.
    /// </summary>
    public static ConvertToReferenceDto CreateConvertToReferenceDto(
        Guid inboxItemId,
        string title = "Reference Item",
        List<string>? tags = null)
    {
        return new ConvertToReferenceDto
        {
            InboxItemId = inboxItemId,
            Title = title,
            Description = "Test description",
            FilePath = "/test/path",
            Tags = tags ?? new List<string>()
        };
    }

    /// <summary>
    /// Creates a test action item.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static ActionItem CreateActionItem(
        string title = "Test Action",
        ActionItemStatus status = ActionItemStatus.Active,
        Guid? contextId = null,
        Guid? projectId = null,
        bool isNextAction = false)
    {
        return new ActionItem
        {
            Title = title,
            Description = "Test description",
            Status = status,
            Priority = Priority.Normal,
            ContextId = contextId,
            ProjectId = projectId,
            IsNextAction = isNextAction,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test project.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static Project CreateProject(
        string title = "Test Project",
        ProjectStatus status = ProjectStatus.Active,
        Priority priority = Priority.Normal)
    {
        return new Project
        {
            Title = title,
            Description = "Test project description",
            DesiredOutcome = "Successful completion",
            Status = status,
            Priority = priority,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test Project for create/update operations.
    /// </summary>
    public static Project CreateProjectInput(
        string title = "New Project",
        string? initialActionTitle = null)
    {
        return new Project
        {
            Title = title,
            Description = "Test description",
            DesiredOutcome = "Test outcome",
            Priority = Priority.Normal,
            InitialActionTitle = initialActionTitle
        };
    }

    /// <summary>
    /// Creates a test reference item.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static ReferenceItem CreateReferenceItem(
        string title = "Test Reference",
        string? description = null,
        string? filePath = null)
    {
        return new ReferenceItem
        {
            Title = title,
            Description = description,
            FilePath = filePath,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Creates a test attachment.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static Attachment CreateAttachment(
        string fileName = "test-file.txt",
        string filePath = "2024/01/abc123_test-file.txt",
        AttachmentType type = AttachmentType.File,
        string? mimeType = "text/plain",
        long? fileSize = 1024,
        Guid? inboxItemId = null,
        Guid? actionItemId = null,
        Guid? projectId = null,
        Guid? referenceItemId = null,
        Guid? somedayMaybeItemId = null)
    {
        return new Attachment
        {
            FileName = fileName,
            FilePath = filePath,
            Type = type,
            MimeType = mimeType,
            FileSize = fileSize,
            InboxItemId = inboxItemId,
            ActionItemId = actionItemId,
            ProjectId = projectId,
            ReferenceItemId = referenceItemId,
            SomedayMaybeItemId = somedayMaybeItemId
        };
    }

    /// <summary>
    /// Creates a test CreateAttachmentDto.
    /// </summary>
    public static CreateAttachmentDto CreateCreateAttachmentDto(
        string fileName = "test-file.txt",
        string filePath = "2024/01/abc123_test-file.txt",
        AttachmentType type = AttachmentType.File,
        string? mimeType = "text/plain",
        long? fileSize = 1024,
        Guid? inboxItemId = null,
        Guid? actionItemId = null,
        Guid? projectId = null,
        Guid? referenceItemId = null,
        Guid? somedayMaybeItemId = null)
    {
        return new CreateAttachmentDto
        {
            FileName = fileName,
            FilePath = filePath,
            Type = type,
            MimeType = mimeType,
            FileSize = fileSize,
            InboxItemId = inboxItemId,
            ActionItemId = actionItemId,
            ProjectId = projectId,
            ReferenceItemId = referenceItemId,
            SomedayMaybeItemId = somedayMaybeItemId
        };
    }

    /// <summary>
    /// Creates a test recurrence pattern.
    /// Note: Do not set Id - let the database generate it for SQLite compatibility.
    /// </summary>
    public static RecurrencePattern CreateRecurrencePattern(
        string templateTitle = "Test Recurring Task",
        RecurrenceType type = RecurrenceType.Fixed,
        RecurrenceFrequency frequency = RecurrenceFrequency.Weekly,
        bool isActive = true)
    {
        return new RecurrencePattern
        {
            TemplateTitle = templateTitle,
            Type = type,
            Frequency = frequency,
            FixedInterval = 1,
            DaysOfWeek = DaysOfWeek.Monday,
            IsActive = isActive,
            TemplatePriority = Priority.Normal,
            CreatedAt = DateTime.UtcNow
        };
    }
}
