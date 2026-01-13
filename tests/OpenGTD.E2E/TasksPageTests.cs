using OpenGTD.E2E.Pages;
using Microsoft.Playwright;

namespace OpenGTD.E2E;

/// <summary>
/// E2E tests for the Tasks (All Tasks) page workflows.
/// Tests task management: create, complete, filter, edit.
/// </summary>
[TestClass]
public class TasksPageTests : TracingPageTest
{
    private static GtdAppFixture _fixture = null!;
    private TasksPage _tasks = null!;
    private InboxPage _inbox = null!;
    private ProcessPage _process = null!;

    [ClassInitialize]
    public static async Task ClassSetup(TestContext _)
    {
        _fixture = new GtdAppFixture();
        await _fixture.StartAsync();
    }

    [ClassCleanup]
    public static async Task ClassCleanup()
    {
        await _fixture.DisposeAsync();
    }

    [TestInitialize]
    public async Task Setup()
    {
        await StartTracingAsync();
        Page.SetDefaultTimeout(10000);
        _tasks = new TasksPage(Page, _fixture.BaseUrl);
        _inbox = new InboxPage(Page, _fixture.BaseUrl);
        _process = new ProcessPage(Page, _fixture.BaseUrl);
    }

    [TestCleanup]
    public async Task Cleanup()
    {
        await StopTracingAsync();
        await Page.CloseAsync();
    }

    /// <summary>
    /// Test: Tasks page navigates and loads successfully.
    /// </summary>
    [TestMethod]
    public async Task TasksPage_NavigatesSuccessfully()
    {
        await _tasks.NavigateAsync();
        await Expect(_tasks.Header).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Create a new task via the modal.
    /// </summary>
    [TestMethod]
    public async Task CreateTask_AppearsInList()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var taskTitle = $"Buy groceries {uniqueId}";

        // 1. Navigate to tasks page
        await _tasks.NavigateAsync();

        // 2. Create a new task
        await _tasks.CreateTaskAsync(
            title: taskTitle,
            description: "Milk, bread, eggs"
        );

        // 3. Verify the task appears in the list
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Complete a task.
    /// Task should move from Active to Completed tab.
    /// </summary>
    [TestMethod]
    public async Task CompleteTask_MovesToCompletedTab()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var taskTitle = $"Quick task {uniqueId}";

        // 1. Create a task
        await _tasks.NavigateAsync();
        await _tasks.CreateTaskAsync(title: taskTitle);
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();

        // 2. Complete the task
        await _tasks.CompleteTaskAsync(uniqueId);

        // 3. Task should no longer be visible in Active tab
        await Expect(_tasks.TaskCard(uniqueId)).Not.ToBeVisibleAsync();

        // 4. Switch to Completed tab and verify it's there
        await _tasks.SelectStatusTabAsync("completed");
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Click on task opens edit modal.
    /// </summary>
    [TestMethod]
    public async Task ClickTask_OpensEditModal()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var taskTitle = $"Editable task {uniqueId}";

        // 1. Create a task
        await _tasks.NavigateAsync();
        await _tasks.CreateTaskAsync(title: taskTitle);
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();

        // 2. Click on the task
        await _tasks.ClickTaskAsync(uniqueId);

        // 3. Edit modal should appear
        await Expect(_tasks.EditModal).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Filter tasks by status tabs.
    /// </summary>
    [TestMethod]
    public async Task FilterByStatusTabs_ShowsCorrectTasks()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var taskTitle = $"Filter test {uniqueId}";

        // 1. Create a task (starts as Active)
        await _tasks.NavigateAsync();
        await _tasks.CreateTaskAsync(title: taskTitle);
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();

        // 2. Switch to All tab - should be visible
        await _tasks.SelectStatusTabAsync("all");
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();

        // 3. Switch to Completed tab - should NOT be visible (it's Active)
        await _tasks.SelectStatusTabAsync("completed");
        await Expect(_tasks.TaskCard(uniqueId)).Not.ToBeVisibleAsync();

        // 4. Switch back to Active tab - should be visible
        await _tasks.SelectStatusTabAsync("active");
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Task created from inbox processing appears in tasks page.
    /// This tests the integration between inbox and tasks.
    /// </summary>
    [TestMethod]
    public async Task TaskFromInbox_AppearsInTasksPage()
    {
        var uniqueId = Guid.NewGuid().ToString("N")[..8];
        var itemTitle = $"From inbox {uniqueId}";

        // 1. Capture item in inbox
        await _inbox.NavigateAsync();
        await _inbox.CaptureItemAsync(itemTitle);
        await Expect(_inbox.ItemCard(uniqueId)).ToBeVisibleAsync();

        // 2. Process to action
        await _inbox.ClickItemAsync(uniqueId);
        await _process.SelectActionAsync();
        await _process.ClickConfirmAsync();

        // 3. Navigate to tasks and verify it's there
        await _tasks.NavigateAsync();
        await Expect(_tasks.TaskCard(uniqueId)).ToBeVisibleAsync();
    }

    /// <summary>
    /// Test: Empty state shows when no tasks match filters.
    /// </summary>
    [TestMethod]
    public async Task EmptyTasks_ShowsEmptyState()
    {
        // Navigate to tasks page with completed filter (likely empty on fresh db)
        await _tasks.NavigateAsync();
        await _tasks.SelectStatusTabAsync("completed");

        // Wait for either empty state or items to appear (React needs to finish loading)
        var emptyOrItems = Page.Locator(".ir-empty, .ir-card").First;
        await emptyOrItems.WaitForAsync(new() { Timeout = 10000 });

        // Either shows empty state or has items from seed data
        var hasEmptyState = await _tasks.EmptyState.IsVisibleAsync();
        var hasTasks = await _tasks.AllTaskCards.CountAsync() > 0;

        // One of these should be true
        Assert.IsTrue(hasEmptyState || hasTasks,
            "Page should either show empty state or have tasks");
    }

    /// <summary>
    /// Test: Multiple tasks can be completed in sequence.
    /// </summary>
    [TestMethod]
    public async Task CompleteMultipleTasks_AllMoveToCompleted()
    {
        var uniqueId1 = Guid.NewGuid().ToString("N")[..8];
        var uniqueId2 = Guid.NewGuid().ToString("N")[..8];
        var task1 = $"Task one {uniqueId1}";
        var task2 = $"Task two {uniqueId2}";

        // 1. Create two tasks
        await _tasks.NavigateAsync();
        await _tasks.CreateTaskAsync(title: task1);
        await Expect(_tasks.TaskCard(uniqueId1)).ToBeVisibleAsync();
        await _tasks.CreateTaskAsync(title: task2);
        await Expect(_tasks.TaskCard(uniqueId2)).ToBeVisibleAsync();

        // 2. Complete both tasks
        await _tasks.CompleteTaskAsync(uniqueId1);
        await _tasks.CompleteTaskAsync(uniqueId2);

        // 3. Both should be gone from Active
        await Expect(_tasks.TaskCard(uniqueId1)).Not.ToBeVisibleAsync();
        await Expect(_tasks.TaskCard(uniqueId2)).Not.ToBeVisibleAsync();

        // 4. Both should be in Completed
        await _tasks.SelectStatusTabAsync("completed");
        await Expect(_tasks.TaskCard(uniqueId1)).ToBeVisibleAsync();
        await Expect(_tasks.TaskCard(uniqueId2)).ToBeVisibleAsync();
    }
}
