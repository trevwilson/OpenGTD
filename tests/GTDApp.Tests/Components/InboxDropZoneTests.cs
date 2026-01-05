using Bunit;
using GTDApp.Features.Attachments;
using GTDApp.Features.Inbox;
using GTDApp.Features.Inbox.UI;
using GTDApp.Shared.DragDrop;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for InboxDropZone - drag-and-drop capture for inbox items.
/// Note: Drop handling is done via JS calling the HandleDropData JSInvokable.
/// Tests simulate this by getting the component instance and calling the method directly.
/// </summary>
public class InboxDropZoneTests : ComponentTestBase
{
    private readonly Mock<IFileStorageService> _mockFileStorage;
    private readonly Mock<IAttachmentService> _mockAttachmentService;

    public InboxDropZoneTests()
    {
        _mockFileStorage = new Mock<IFileStorageService>();
        _mockAttachmentService = new Mock<IAttachmentService>();

        // Register additional services needed by InboxDropZone
        Services.AddSingleton(_mockFileStorage.Object);
        Services.AddSingleton(_mockAttachmentService.Object);

        // Mock the JS registration calls that happen in OnAfterRenderAsync
        JSInterop.SetupVoid("GTD.dropHandler.register", _ => true);
        JSInterop.SetupVoid("GTD.dropHandler.unregister", _ => true);
    }

    #region Basic Rendering

    [Test]
    public void RendersStandaloneMode_ByDefault()
    {
        // Act
        var cut = Render<InboxDropZone>();

        // Assert - standalone has "Drop to Inbox" text
        cut.Markup.Should().Contain("Drop to Inbox");
        cut.Find(".inbox-drop-zone").Should().NotBeNull();
        cut.FindAll(".inbox-drop-zone--fullpage").Should().BeEmpty();
    }

    [Test]
    public void RendersFullPageMode_WhenFullPageIsTrue()
    {
        // Act
        var cut = Render<InboxDropZone>(p => p
            .Add(x => x.FullPage, true));

        // Assert
        cut.Find(".inbox-drop-zone--fullpage").Should().NotBeNull();
    }

    [Test]
    public void ShowsDropIcon_InDefaultState()
    {
        // Act
        var cut = Render<InboxDropZone>();

        // Assert
        cut.Markup.Should().Contain("📥");
    }

    #endregion

    #region Drag Events

    [Test]
    public async Task DragEnter_ShowsDragOverState()
    {
        // Arrange
        var cut = Render<InboxDropZone>();

        // Act
        var dropZone = cut.Find(".inbox-drop-zone");
        await dropZone.DragEnterAsync(new DragEventArgs());

        // Assert
        cut.Find(".inbox-drop-zone").ClassList.Should().Contain("drag-over");
    }

    [Test]
    public async Task DragLeave_RemovesDragOverState()
    {
        // Arrange
        var cut = Render<InboxDropZone>();

        var dropZone = cut.Find(".inbox-drop-zone");
        await dropZone.DragEnterAsync(new DragEventArgs());

        // Act
        await dropZone.DragLeaveAsync(new DragEventArgs());

        // Assert
        cut.Find(".inbox-drop-zone").ClassList.Should().NotContain("drag-over");
    }

    [Test]
    public async Task MultipleDragEnters_MaintainsDragOverState()
    {
        // Arrange - test nested drag enter/leave (common with child elements)
        var cut = Render<InboxDropZone>();
        var dropZone = cut.Find(".inbox-drop-zone");

        // Act - simulate nested drag enters (parent + child)
        await dropZone.DragEnterAsync(new DragEventArgs());
        await dropZone.DragEnterAsync(new DragEventArgs());
        await dropZone.DragLeaveAsync(new DragEventArgs()); // Child leaves

        // Assert - should still be in drag-over state (counter > 0)
        cut.Find(".inbox-drop-zone").ClassList.Should().Contain("drag-over");
    }

    [Test]
    public async Task DragEnter_ShowsDropText()
    {
        // Arrange
        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DragEnterAsync(new DragEventArgs());

        // Assert
        cut.Markup.Should().Contain("Drop here");
    }

    [Test]
    public async Task FullPage_ShowsOverlay_WhenDragOver()
    {
        // Arrange
        var cut = Render<InboxDropZone>(p => p
            .Add(x => x.FullPage, true));

        // Act
        await cut.Find(".inbox-drop-zone").DragEnterAsync(new DragEventArgs());

        // Assert
        cut.Find(".inbox-drop-overlay").Should().NotBeNull();
        cut.Markup.Should().Contain("Drop to add to Inbox");
    }

    #endregion

    #region Drop Handling (via JSInvokable HandleDropData)

    [Test]
    public async Task HandleDropData_ClearsDragOverState()
    {
        // Arrange
        var cut = Render<InboxDropZone>();
        await cut.Find(".inbox-drop-zone").DragEnterAsync(new DragEventArgs());
        cut.Find(".inbox-drop-zone").ClassList.Should().Contain("drag-over");

        // Act - simulate JS calling the HandleDropData method with null
        // Use InvokeAsync to run in Blazor's synchronization context
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(null!));

        // Assert
        cut.Find(".inbox-drop-zone").ClassList.Should().NotContain("drag-over");
    }

    [Test]
    public async Task HandleDropData_WithUrl_CreatesInboxItem()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            Urls = new List<string> { "https://example.com/article" },
            DetectedSource = DropSourceType.WebUrl
        };

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "example.com", Type = "Link" });

        var cut = Render<InboxDropZone>();

        // Act - simulate JS calling the HandleDropData method
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Link &&
            dto.SourcePath == "https://example.com/article")), Times.Once);
    }

    [Test]
    public async Task HandleDropData_WithText_CreatesNoteItem()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            PlainText = "Remember to buy groceries",
            DetectedSource = DropSourceType.Unknown
        };

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Remember to buy groceries", Type = "Note" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Note &&
            dto.Description == "Remember to buy groceries")), Times.Once);
    }

    [Test]
    public async Task HandleDropData_WithGmailUrl_CreatesEmailItem()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            Urls = new List<string> { "https://mail.google.com/mail/u/0/#inbox/ABC123" },
            DetectedSource = DropSourceType.GmailUrl
        };

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Email to review", Type = "Email" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Email &&
            dto.ExternalSource == "Gmail")), Times.Once);
    }

    [Test]
    public async Task HandleDropData_FiresOnItemAddedCallback()
    {
        // Arrange
        var callbackFired = false;
        var dropData = new DropDataDto
        {
            PlainText = "Test note",
            DetectedSource = DropSourceType.Unknown
        };

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Test note", Type = "Note" });

        var cut = Render<InboxDropZone>(p => p
            .Add(x => x.OnItemAdded, EventCallback.Factory.Create(this, () => callbackFired = true)));

        // Act
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        callbackFired.Should().BeTrue();
    }

    #endregion

    #region Error Handling

    [Test]
    public async Task HandleDropData_WithNullData_ShowsErrorMessage()
    {
        // Arrange
        var cut = Render<InboxDropZone>();

        // Act - simulate JS calling with null data
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(null!));

        // Assert
        cut.Markup.Should().Contain("No data found");
    }

    [Test]
    public async Task HandleDropData_WithNoContent_ShowsErrorMessage()
    {
        // Arrange - empty DropDataDto has HasContent = false
        var dropData = new DropDataDto();
        var cut = Render<InboxDropZone>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        cut.Markup.Should().Contain("No data found");
    }

    #endregion

    #region Message Display

    [Test]
    public async Task HandleDropData_Success_ShowsConfirmationMessage()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            PlainText = "Important note",
            DetectedSource = DropSourceType.Unknown
        };

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Important note", Type = "Note" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.InvokeAsync(() => cut.Instance.HandleDropData(dropData));

        // Assert
        cut.Markup.Should().Contain("Added: Important note");
    }

    #endregion
}
