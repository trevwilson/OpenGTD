using Bunit;
using GTDApp.Features.Actions;
using GTDApp.Features.Attachments;
using GTDApp.Features.Contexts;
using GTDApp.Features.Inbox;
using GTDApp.Features.Processing;
using GTDApp.Features.Projects;
using GTDApp.Features.Reference;
using GTDApp.Features.SomedayMaybe;
using GTDApp.Shared;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Components;

/// <summary>
/// Base class for Blazor component tests using bUnit.
/// Provides common service mocks and test infrastructure.
/// </summary>
public abstract class ComponentTestBase : BunitContext
{
    // Common service mocks
    protected Mock<IInboxService> MockInboxService { get; }
    protected Mock<IInboxParserService> MockInboxParserService { get; }
    protected Mock<IContextService> MockContextService { get; }
    protected Mock<IProjectService> MockProjectService { get; }
    protected Mock<IActionService> MockActionService { get; }
    protected Mock<IProcessingService> MockProcessingService { get; }
    protected Mock<ISomedayMaybeService> MockSomedayMaybeService { get; }
    protected Mock<IReferenceService> MockReferenceService { get; }
    protected Mock<IAttachmentService> MockAttachmentService { get; }
    protected Mock<IFileStorageService> MockFileStorageService { get; }
    protected Mock<NavigationManager> MockNavigationManager { get; }

    // Track navigation for assertions
    protected List<string> NavigatedUrls { get; } = new();

    protected ComponentTestBase()
    {
        // Initialize mocks
        MockInboxService = new Mock<IInboxService>();
        MockInboxParserService = new Mock<IInboxParserService>();
        MockContextService = new Mock<IContextService>();
        MockProjectService = new Mock<IProjectService>();
        MockActionService = new Mock<IActionService>();
        MockProcessingService = new Mock<IProcessingService>();
        MockSomedayMaybeService = new Mock<ISomedayMaybeService>();
        MockReferenceService = new Mock<IReferenceService>();
        MockAttachmentService = new Mock<IAttachmentService>();
        MockFileStorageService = new Mock<IFileStorageService>();
        MockNavigationManager = new Mock<NavigationManager>();

        // Register services with DI
        Services.AddSingleton(MockInboxService.Object);
        Services.AddSingleton(MockInboxParserService.Object);
        Services.AddSingleton(MockContextService.Object);
        Services.AddSingleton(MockProjectService.Object);
        Services.AddSingleton(MockActionService.Object);
        Services.AddSingleton(MockProcessingService.Object);
        Services.AddSingleton(MockSomedayMaybeService.Object);
        Services.AddSingleton(MockReferenceService.Object);
        Services.AddSingleton(MockAttachmentService.Object);
        Services.AddSingleton(MockFileStorageService.Object);

        // Setup default empty returns for common service calls
        SetupDefaultServiceBehavior();

        // Setup JSInterop to handle any JS calls
        SetupJSInterop();
    }

    /// <summary>
    /// Sets up default service behavior with empty/safe returns.
    /// Override in derived tests to customize.
    /// </summary>
    protected virtual void SetupDefaultServiceBehavior()
    {
        // InboxService defaults
        MockInboxService
            .Setup(x => x.GetUnprocessedItemsAsync())
            .ReturnsAsync(new List<InboxItemDto>());

        MockInboxService
            .Setup(x => x.GetUnprocessedCountAsync())
            .ReturnsAsync(0);

        MockInboxService
            .Setup(x => x.GetNextUnprocessedItemAsync())
            .ReturnsAsync((InboxItemDto?)null);

        // InboxParserService defaults - return empty parse result
        MockInboxParserService
            .Setup(x => x.Parse(It.IsAny<string>(), It.IsAny<IEnumerable<ContextDto>>(), It.IsAny<IEnumerable<ProjectDto>>()))
            .Returns((string input, IEnumerable<ContextDto> _, IEnumerable<ProjectDto> _) =>
                new ParseResult(input, null, null, null, null, null, null, null));

        // ContextService defaults
        MockContextService
            .Setup(x => x.GetActiveContextsAsync())
            .ReturnsAsync(new List<ContextDto>());

        // ProjectService defaults
        MockProjectService
            .Setup(x => x.GetActiveProjectsAsync())
            .ReturnsAsync(new List<ProjectDto>());

        // ActionService defaults
        MockActionService
            .Setup(x => x.GetAllActionsAsync(It.IsAny<ActionFilterDto>()))
            .ReturnsAsync(new List<ActionItemDto>());

        // AttachmentService defaults
        MockAttachmentService
            .Setup(x => x.GetByInboxItemIdAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<AttachmentDto>());

        MockAttachmentService
            .Setup(x => x.GetByActionItemIdAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<AttachmentDto>());

        MockAttachmentService
            .Setup(x => x.GetByProjectIdAsync(It.IsAny<int>()))
            .ReturnsAsync(new List<AttachmentDto>());

        // ReferenceService defaults
        MockReferenceService
            .Setup(x => x.GetAllTagsAsync())
            .ReturnsAsync(new List<TagDto>());
    }

    /// <summary>
    /// Sets up bUnit's JSInterop to handle common JS calls.
    /// Components with JS interop need this to avoid exceptions.
    /// </summary>
    protected virtual void SetupJSInterop()
    {
        // Set JSInterop to loose mode - allows any unplanned JS calls
        JSInterop.Mode = JSRuntimeMode.Loose;

        // Setup specific common JS calls for more control if needed
        JSInterop.SetupVoid("GTD.processingKeyboard.register");
        JSInterop.SetupVoid("GTD.processingKeyboard.unregister");
        JSInterop.SetupVoid("GTD.processingKeyboard.blurActiveElement");
        JSInterop.SetupVoid("GTD.formKeyboard.register");
        JSInterop.SetupVoid("GTD.formKeyboard.unregister");
        JSInterop.SetupVoid("GTD.formKeyboard.focusElement");
        JSInterop.SetupVoid("eval");
    }

    /// <summary>
    /// Helper to create a sample InboxItemDto for testing.
    /// </summary>
    protected static InboxItemDto CreateInboxItem(
        int id = 1,
        string title = "Test Item",
        string? description = null,
        string type = "Thought",
        string? sourcePath = null,
        DateTime? capturedAt = null)
    {
        return new InboxItemDto
        {
            Id = id,
            Title = title,
            Description = description,
            Type = type,
            SourcePath = sourcePath,
            CapturedAt = capturedAt ?? DateTime.UtcNow
        };
    }

    /// <summary>
    /// Helper to create a sample ContextDto for testing.
    /// </summary>
    protected static ContextDto CreateContext(
        int id = 1,
        string name = "TestContext",
        string? icon = "📍")
    {
        return new ContextDto
        {
            Id = id,
            Name = name,
            DisplayName = name,
            Icon = icon,
            IsActive = true
        };
    }

    /// <summary>
    /// Helper to create a sample ProjectDto for testing.
    /// </summary>
    protected static ProjectDto CreateProject(
        int id = 1,
        string title = "Test Project",
        string? desiredOutcome = null)
    {
        return new ProjectDto
        {
            Id = id,
            Title = title,
            DesiredOutcome = desiredOutcome,
            Status = ProjectStatus.Active,
            Priority = Priority.Normal
        };
    }

    /// <summary>
    /// Helper to create a sample ActionItemDto for testing.
    /// </summary>
    protected static ActionItemDto CreateAction(
        int id = 1,
        string title = "Test Action",
        ActionItemStatus status = ActionItemStatus.Active,
        bool isNextAction = false)
    {
        return new ActionItemDto
        {
            Id = id,
            Title = title,
            Status = status,
            IsNextAction = isNextAction,
            Priority = Priority.Normal,
            Prerequisites = new List<TaskDependencyDto>(),
            Dependents = new List<TaskDependencyDto>()
        };
    }

    /// <summary>
    /// Invokes the OnChange handler on the mock InboxService.
    /// Useful for testing component responses to data changes.
    /// </summary>
    /// <remarks>
    /// Note: OnChange is a Func&lt;Task&gt;? not a standard event, so we capture
    /// the handler when it's subscribed and invoke it directly.
    /// </remarks>
    protected async Task InvokeInboxServiceOnChangeAsync()
    {
        // The OnChange is captured when the component subscribes
        // We need to invoke it to simulate data changes
        if (_inboxOnChangeHandler != null)
        {
            await _inboxOnChangeHandler();
        }
    }

    private Func<Task>? _inboxOnChangeHandler;

    /// <summary>
    /// Sets up capture of the InboxService.OnChange subscription.
    /// Call this before rendering a component that subscribes to OnChange.
    /// </summary>
    protected void CaptureInboxOnChange()
    {
        MockInboxService.SetupAdd(x => x.OnChange += It.IsAny<Func<Task>>())
            .Callback<Func<Task>>(handler => _inboxOnChangeHandler = handler);
    }
}
