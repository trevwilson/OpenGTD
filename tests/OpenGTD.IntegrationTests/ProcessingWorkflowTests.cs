using OpenGTD.Features.Actions;
using OpenGTD.Features.Attachments;
using OpenGTD.Features.Contexts;
using OpenGTD.Features.Inbox;
using OpenGTD.Features.Processing;
using OpenGTD.Features.Projects;
using OpenGTD.Features.Reference;
using OpenGTD.Features.SomedayMaybe;
using OpenGTD.Features.WeeklyReview;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication;

namespace OpenGTD.IntegrationTests;

/// <summary>
/// Integration tests for the GTD processing workflow.
/// These tests verify behavior that unit tests cannot cover:
/// - DI wiring correctness
/// - Concurrent database operations
/// - Multi-service transaction boundaries
/// </summary>
[NotInParallel(nameof(ProcessingWorkflowTests))]
public class ProcessingWorkflowTests : IntegrationTestBase
{
    /// <summary>
    /// Verifies all application services can be resolved from the DI container.
    /// This catches registration bugs in DependencyInjection.cs that unit tests
    /// cannot detect (since they manually wire dependencies).
    /// </summary>
    [Test]
    public void AllServices_CanBeResolvedFromContainer()
    {
        // Act & Assert - Each GetRequiredService throws if registration is missing
        Services.GetRequiredService<IInboxService>().Should().NotBeNull();
        Services.GetRequiredService<IInboxParserService>().Should().NotBeNull();
        Services.GetRequiredService<IProcessingService>().Should().NotBeNull();
        Services.GetRequiredService<IActionService>().Should().NotBeNull();
        Services.GetRequiredService<IProjectService>().Should().NotBeNull();
        Services.GetRequiredService<IContextService>().Should().NotBeNull();
        Services.GetRequiredService<ISomedayMaybeService>().Should().NotBeNull();
        Services.GetRequiredService<IReferenceService>().Should().NotBeNull();
        Services.GetRequiredService<IWeeklyReviewService>().Should().NotBeNull();
        Services.GetRequiredService<IAttachmentService>().Should().NotBeNull();
        Services.GetRequiredService<IFileStorageService>().Should().NotBeNull();
        Services.GetRequiredService<IAuthenticationSchemeProvider>().Should().NotBeNull();
    }

    /// <summary>
    /// Tests concurrent processing of the same inbox item.
    /// This verifies database-level behavior that mocks cannot replicate:
    /// when two operations race to process the same item, exactly one should
    /// succeed and the other should return a graceful failure.
    /// </summary>
    [Test]
    public async Task ConcurrentProcessing_OnlyOneSucceeds()
    {
        // Arrange
        var inboxService = Services.GetRequiredService<IInboxService>();

        // Use unique title to avoid conflicts with parallel test runs
        var uniqueTitle = $"Race condition test item {Guid.NewGuid():N}";
        var inboxItem = await inboxService.CreateAsync(uniqueTitle);

        // Use a barrier to ensure both tasks start processing at the same time
        using var barrier = new Barrier(2);

        var dto = new ConvertToActionDto
        {
            InboxItemId = inboxItem.Id,
            Title = inboxItem.Title
        };

        // Act - Start two concurrent processing attempts
        // Each task needs its own DI scope since DbContext is not thread-safe
        var task1 = Task.Run(async () =>
        {
            using var scope = CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IProcessingService>();
            barrier.SignalAndWait();
            return await service.ConvertToActionAsync(dto);
        });

        var task2 = Task.Run(async () =>
        {
            using var scope = CreateScope();
            var service = scope.ServiceProvider.GetRequiredService<IProcessingService>();
            barrier.SignalAndWait();
            return await service.ConvertToActionAsync(dto);
        });

        var results = await Task.WhenAll(task1, task2);

        // Assert - Exactly one succeeded, one failed gracefully (no exceptions)
        var successCount = results.Count(r => r.Success);
        var failureCount = results.Count(r => !r.Success);

        successCount.Should().Be(1, "exactly one processing attempt should succeed");
        failureCount.Should().Be(1, "exactly one processing attempt should fail gracefully");

        // The failure should indicate the item was already processed
        var failedResult = results.First(r => !r.Success);
        failedResult.ErrorMessage.Should().Contain("already processed");

        // Key invariant: only one action was created
        using var assertContext = CreateAssertContext();
        var actionCount = assertContext.ActionItems.Count(a => a.Title == inboxItem.Title);
        actionCount.Should().Be(1, "only one action should be created despite concurrent attempts");

        // Inbox item should be deleted
        var inboxExists = assertContext.InboxItems.Any(i => i.Id == inboxItem.Id);
        inboxExists.Should().BeFalse("inbox item should be deleted after processing");
    }
}
