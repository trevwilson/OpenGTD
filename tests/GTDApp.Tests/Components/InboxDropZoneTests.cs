using Bunit;
using FluentAssertions;
using GTDApp.Features.Attachments;
using GTDApp.Features.Inbox;
using GTDApp.Features.Inbox.UI;
using GTDApp.Shared.DragDrop;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for InboxDropZone - drag-and-drop capture for inbox items.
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
    public async Task DragOver_MaintainsDragOverState()
    {
        // Arrange
        var cut = Render<InboxDropZone>();

        // Act
        var dropZone = cut.Find(".inbox-drop-zone");
        await dropZone.DragOverAsync(new DragEventArgs());

        // Assert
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

    #region Drop Handling

    [Test]
    public async Task Drop_ClearsDragOverState()
    {
        // Arrange - set up JS mock to return null (simulating empty drop)
        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(null!);

        var cut = Render<InboxDropZone>();
        await cut.Find(".inbox-drop-zone").DragEnterAsync(new DragEventArgs());

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());

        // Assert
        cut.Find(".inbox-drop-zone").ClassList.Should().NotContain("drag-over");
    }

    [Test]
    public async Task Drop_WithUrl_CreatesInboxItem()
    {
        // Arrange - HasContent and PrimaryUrl are computed from Urls
        var dropData = new DropDataDto
        {
            Urls = new List<string> { "https://example.com/article" },
            DetectedSource = DropSourceType.WebUrl
        };

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "example.com", Type = "Link" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());

        // Wait for async processing
        await Task.Delay(100);
        cut.Render();

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Link &&
            dto.SourcePath == "https://example.com/article")), Times.Once);
    }

    [Test]
    public async Task Drop_WithText_CreatesNoteItem()
    {
        // Arrange - HasContent computed from PlainText
        var dropData = new DropDataDto
        {
            PlainText = "Remember to buy groceries",
            DetectedSource = DropSourceType.Unknown
        };

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Remember to buy groceries", Type = "Note" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(100);
        cut.Render();

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Note &&
            dto.Description == "Remember to buy groceries")), Times.Once);
    }

    [Test]
    public async Task Drop_WithGmailUrl_CreatesEmailItem()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            Urls = new List<string> { "https://mail.google.com/mail/u/0/#inbox/ABC123" },
            DetectedSource = DropSourceType.GmailUrl
        };

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Email to review", Type = "Email" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(100);
        cut.Render();

        // Assert
        MockInboxService.Verify(x => x.CreateAsync(It.Is<CreateInboxItemDto>(dto =>
            dto.Type == InboxItemType.Email &&
            dto.ExternalSource == "Gmail")), Times.Once);
    }

    [Test]
    public async Task Drop_FiresOnItemAddedCallback()
    {
        // Arrange
        var callbackFired = false;
        var dropData = new DropDataDto
        {
            PlainText = "Test note",
            DetectedSource = DropSourceType.Unknown
        };

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Test note", Type = "Note" });

        var cut = Render<InboxDropZone>(p => p
            .Add(x => x.OnItemAdded, EventCallback.Factory.Create(this, () => callbackFired = true)));

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(100);

        // Assert
        callbackFired.Should().BeTrue();
    }

    #endregion

    #region Error Handling

    [Test]
    public async Task Drop_WithNullData_ShowsErrorMessage()
    {
        // Arrange
        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(null!);

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(50);
        cut.Render();

        // Assert
        cut.Markup.Should().Contain("Drop failed");
    }

    [Test]
    public async Task Drop_WithNoContent_ShowsErrorMessage()
    {
        // Arrange - empty DropDataDto has HasContent = false
        var dropData = new DropDataDto();

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(50);
        cut.Render();

        // Assert
        cut.Markup.Should().Contain("No data found");
    }

    #endregion

    #region Message Display

    [Test]
    public async Task SuccessfulDrop_ShowsConfirmationMessage()
    {
        // Arrange
        var dropData = new DropDataDto
        {
            PlainText = "Important note",
            DetectedSource = DropSourceType.Unknown
        };

        JSInterop.Setup<DropDataDto>("GTD.inboxDrop.getDropData")
            .SetResult(dropData);

        MockInboxService
            .Setup(x => x.CreateAsync(It.IsAny<CreateInboxItemDto>()))
            .ReturnsAsync(new InboxItemDto { Id = 1, Title = "Important note", Type = "Note" });

        var cut = Render<InboxDropZone>();

        // Act
        await cut.Find(".inbox-drop-zone").DropAsync(new DragEventArgs());
        await Task.Delay(100);
        cut.Render();

        // Assert
        cut.Markup.Should().Contain("Added: Important note");
    }

    #endregion
}
