using System.Net;
using System.Net.Http.Json;
using OpenGTD.Features.Inbox;

namespace OpenGTD.IntegrationTests;

/// <summary>
/// HTTP endpoint tests for the Inbox API.
/// Tests routing, status codes, and request/response handling.
/// </summary>
[NotInParallel(nameof(InboxEndpointsTests))]
public class InboxEndpointsTests : IntegrationTestBase
{
    #region GET /api/inbox

    [Test]
    public async Task GetInboxItems_ReturnsOkWithEmptyList_WhenNoItems()
    {
        // Act
        var response = await Client.GetAsync("/api/inbox");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<InboxItem>>();
        items.Should().BeEmpty();
    }

    [Test]
    public async Task GetInboxItems_ReturnsAllItems_WhenItemsExist()
    {
        // Arrange
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Item 1" });
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Item 2" });

        // Act
        var response = await Client.GetAsync("/api/inbox");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await response.Content.ReadFromJsonAsync<List<InboxItem>>();
        items.Should().HaveCount(2);
    }

    #endregion

    #region GET /api/inbox/count

    [Test]
    public async Task GetInboxCount_ReturnsZero_WhenNoItems()
    {
        // Act
        var response = await Client.GetAsync("/api/inbox/count");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CountResponse>();
        result!.Count.Should().Be(0);
    }

    [Test]
    public async Task GetInboxCount_ReturnsCorrectCount_WhenItemsExist()
    {
        // Arrange
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Item 1" });
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Item 2" });
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Item 3" });

        // Act
        var response = await Client.GetAsync("/api/inbox/count");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var result = await response.Content.ReadFromJsonAsync<CountResponse>();
        result!.Count.Should().Be(3);
    }

    private record CountResponse(int Count);

    #endregion

    #region GET /api/inbox/next

    [Test]
    public async Task GetNextItem_ReturnsNotFound_WhenNoItems()
    {
        // Act
        var response = await Client.GetAsync("/api/inbox/next");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetNextItem_ReturnsOldestItem_WhenItemsExist()
    {
        // Arrange
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "First" });
        await Task.Delay(10); // Ensure different timestamps
        await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Second" });

        // Act
        var response = await Client.GetAsync("/api/inbox/next");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = await response.Content.ReadFromJsonAsync<InboxItem>();
        item!.Title.Should().Be("First");
    }

    #endregion

    #region GET /api/inbox/{id}

    [Test]
    public async Task GetById_ReturnsNotFound_WhenItemDoesNotExist()
    {
        // Act
        var response = await Client.GetAsync($"/api/inbox/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task GetById_ReturnsItem_WhenExists()
    {
        // Arrange
        var createResponse = await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "Test Item" });
        var created = await createResponse.Content.ReadFromJsonAsync<InboxItem>();

        // Act
        var response = await Client.GetAsync($"/api/inbox/{created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var item = await response.Content.ReadFromJsonAsync<InboxItem>();
        item!.Id.Should().Be(created.Id);
        item.Title.Should().Be("Test Item");
    }

    #endregion

    #region POST /api/inbox

    [Test]
    public async Task CreateItem_ReturnsCreated_WithLocationHeader()
    {
        // Arrange
        var dto = new InboxItem { Title = "New Item", Description = "Test description" };

        // Act
        var response = await Client.PostAsJsonAsync("/api/inbox", dto);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var item = await response.Content.ReadFromJsonAsync<InboxItem>();
        item!.Title.Should().Be("New Item");
        item.Description.Should().Be("Test description");
        item.Id.Should().NotBeEmpty();
    }

    [Test]
    public async Task CreateItem_PersistsToDatabase()
    {
        // Arrange
        var dto = new InboxItem { Title = "Persistent Item" };

        // Act
        var createResponse = await Client.PostAsJsonAsync("/api/inbox", dto);
        var created = await createResponse.Content.ReadFromJsonAsync<InboxItem>();

        // Assert - verify via separate GET
        var getResponse = await Client.GetAsync($"/api/inbox/{created!.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        var fetched = await getResponse.Content.ReadFromJsonAsync<InboxItem>();
        fetched!.Title.Should().Be("Persistent Item");
    }

    #endregion

    #region DELETE /api/inbox/{id}

    [Test]
    public async Task DeleteItem_ReturnsNoContent_WhenExists()
    {
        // Arrange
        var createResponse = await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "To Delete" });
        var created = await createResponse.Content.ReadFromJsonAsync<InboxItem>();

        // Act
        var response = await Client.DeleteAsync($"/api/inbox/{created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Test]
    public async Task DeleteItem_RemovesFromDatabase()
    {
        // Arrange
        var createResponse = await Client.PostAsJsonAsync("/api/inbox", new InboxItem { Title = "To Delete" });
        var created = await createResponse.Content.ReadFromJsonAsync<InboxItem>();

        // Act
        await Client.DeleteAsync($"/api/inbox/{created!.Id}");

        // Assert - item should no longer exist
        var getResponse = await Client.GetAsync($"/api/inbox/{created.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task DeleteItem_ReturnsNotFound_WhenDoesNotExist()
    {
        // Act
        var response = await Client.DeleteAsync($"/api/inbox/{Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion
}
