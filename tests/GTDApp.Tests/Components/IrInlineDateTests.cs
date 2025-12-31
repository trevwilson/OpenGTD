using Bunit;
using FluentAssertions;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrInlineDate - inline editable date field with relative formatting.
/// </summary>
public class IrInlineDateTests : GTDApp.Tests.Components.ComponentTestBase, System.IDisposable, System.IAsyncDisposable{
    [Test]
    public void DisplaysAddDateButton_WhenNoValue()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, null));

        // Assert
        var button = cut.Find(".ir-inline-date-add");
        button.Should().NotBeNull();
        button.TextContent.Should().Contain("Add date");
        button.TextContent.Should().Contain("+");
    }

    [Test]
    public void DisplaysLabelInAddButton_WhenLabelProvidedAndNoValue()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, null)
            .Add(x => x.Label, "Due"));

        // Assert
        var button = cut.Find(".ir-inline-date-add");
        button.TextContent.Should().Contain("Due");
    }

    [Test]
    public void DisplaysLabel_WhenValuePresent()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.Label, "Due"));

        // Assert
        cut.Markup.Should().Contain("Due:");
        cut.Find(".ir-inline-date-label").TextContent.Should().Be("Due:");
    }

    [Test]
    public void FormatsAsToday_WhenDateIsToday()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, DateTime.Today));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be("Today");
    }

    [Test]
    public void FormatsAsTomorrow_WhenDateIsTomorrow()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, DateTime.Today.AddDays(1)));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be("Tomorrow");
    }

    [Test]
    public void FormatsAsYesterday_WhenDateIsYesterday()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, DateTime.Today.AddDays(-1)));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be("Yesterday");
    }

    [Test]
    [Arguments(2)]
    [Arguments(3)]
    [Arguments(4)]
    [Arguments(5)]
    [Arguments(6)]
    public void FormatsAsWeekday_WhenWithinNext7Days(int daysAhead)
    {
        // Arrange
        var date = DateTime.Today.AddDays(daysAhead);
        var expectedWeekday = date.ToString("dddd");

        // Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, date));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be(expectedWeekday);
    }

    [Test]
    public void FormatsAsMonthDay_WhenSameYearButNotSoon()
    {
        // Arrange - 30 days from now (same year, but not within 7 days)
        var date = DateTime.Today.AddDays(30);
        // Ensure it's the same year for this test
        if (date.Year != DateTime.Today.Year)
        {
            date = new DateTime(DateTime.Today.Year, 6, 15);
        }
        var expectedFormat = date.ToString("MMM d");

        // Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, date));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be(expectedFormat);
    }

    [Test]
    public void FormatsWithYear_WhenDifferentYear()
    {
        // Arrange - A date from a different year
        var date = new DateTime(DateTime.Today.Year + 1, 3, 15);
        var expectedFormat = date.ToString("MMM d, yyyy");

        // Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, date));

        // Assert
        cut.Find(".ir-inline-date-value").TextContent.Should().Be(expectedFormat);
    }

    [Test]
    public async Task ClickDisplay_EntersEditMode()
    {
        // Arrange
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, DateTime.Today));

        // Act - Click the display
        await cut.Find(".ir-inline-date-display").ClickAsync(new());

        // Assert - Should show date input
        cut.Find("input[type='date']").Should().NotBeNull();
        cut.Find(".ir-inline-date-editing").Should().NotBeNull();
    }

    [Test]
    public async Task ClickAddButton_EntersEditMode()
    {
        // Arrange
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, null));

        // Act - Click the add button
        await cut.Find(".ir-inline-date-add").ClickAsync(new());

        // Assert - Should show date input
        cut.Find("input[type='date']").Should().NotBeNull();
    }

    [Test]
    public async Task Click_DoesNotEnterEditMode_WhenReadOnly()
    {
        // Arrange
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ReadOnly, true));

        // Act - Click the display
        await cut.Find(".ir-inline-date-display").ClickAsync(new());

        // Assert - Should not show date input
        cut.FindAll("input[type='date']").Should().BeEmpty();
    }

    [Test]
    public async Task SelectingDate_UpdatesValue()
    {
        // Arrange
        DateTime? newValue = null;
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-date-display").ClickAsync(new());
        var input = cut.Find("input[type='date']");

        // Act - Select a new date
        var selectedDate = DateTime.Today.AddDays(10);
        await input.ChangeAsync(new() { Value = selectedDate.ToString("yyyy-MM-dd") });

        // Assert
        newValue.Should().Be(selectedDate);
    }

    [Test]
    public async Task ClearingDate_SetsValueToNull()
    {
        // Arrange
        DateTime? newValue = DateTime.Today;
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => newValue = v)));

        // Enter edit mode
        await cut.Find(".ir-inline-date-display").ClickAsync(new());
        var input = cut.Find("input[type='date']");

        // Act - Clear the date
        await input.ChangeAsync(new() { Value = "" });

        // Assert
        newValue.Should().BeNull();
    }

    [Test]
    public async Task OnChange_FiresWhenValueChanges()
    {
        // Arrange
        var changeCalled = false;
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, _ => { }))
            .Add(x => x.OnChange, EventCallback.Factory.Create(this, () => changeCalled = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-date-display").ClickAsync(new());
        var input = cut.Find("input[type='date']");

        // Act - Select a new date
        var selectedDate = DateTime.Today.AddDays(5);
        await input.ChangeAsync(new() { Value = selectedDate.ToString("yyyy-MM-dd") });

        // Assert
        changeCalled.Should().BeTrue();
    }

    [Test]
    public async Task Blur_ClosesEditModeWithoutChanging()
    {
        // Arrange
        var valueChanged = false;
        var cut = Render<IrInlineDate>(p => p
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, _ => valueChanged = true)));

        // Enter edit mode
        await cut.Find(".ir-inline-date-display").ClickAsync(new());
        var input = cut.Find("input[type='date']");

        // Act - Just blur without selecting (e.g., click elsewhere)
        await input.BlurAsync(new());

        // Assert - Should exit edit mode without changing value
        valueChanged.Should().BeFalse();
        cut.FindAll("input[type='date']").Should().BeEmpty();
    }

    [Test]
    public void AppliesEmptyClass_WhenNoValue()
    {
        // Arrange & Act
        var cut = Render<IrInlineDate>(p => p.Add(x => x.Value, null));

        // Assert
        cut.Find(".ir-inline-date-empty").Should().NotBeNull();
    }
}