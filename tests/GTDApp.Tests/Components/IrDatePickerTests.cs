using Bunit;
using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Tests for IrDatePicker - date selection component with presets, calendar, and search.
/// </summary>
public class IrDatePickerTests : ComponentTestBase
{
    #region Collapsed State Rendering

    [Test]
    public void InputMode_WithNoValue_ShowsPlaceholder()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Placeholder, "Select date..."));

        // Assert
        var trigger = cut.Find(".ir-date-picker__trigger");
        trigger.TextContent.Should().Contain("Select date...");
        cut.Find(".ir-date-picker__arrow").Should().NotBeNull();
    }

    [Test]
    public void InputMode_WithValue_ShowsFormattedDate()
    {
        // Arrange
        var testDate = DateTime.Today;

        // Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        // Assert - Today shows as "Today"
        var trigger = cut.Find(".ir-date-picker__trigger");
        trigger.TextContent.Should().Contain("Today");
    }

    [Test]
    public void InputMode_WithLabel_ShowsLabelWithValue()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Label, "Due")
            .Add(x => x.Value, DateTime.Today));

        // Assert
        cut.Find(".ir-date-picker__label").TextContent.Should().Contain("Due");
    }

    [Test]
    public void TagMode_WithNoValue_ShowsAddPrompt()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Tag)
            .Add(x => x.Label, "Due"));

        // Assert
        var trigger = cut.Find(".ir-date-picker__trigger");
        trigger.TextContent.Should().Contain("+ Add due");
    }

    [Test]
    public void TagMode_WithValue_ShowsValueAndClearButton()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Tag)
            .Add(x => x.Value, DateTime.Today));

        // Assert
        cut.Find(".ir-date-picker__value").Should().NotBeNull();
        cut.Find(".ir-date-picker__clear").Should().NotBeNull();
    }

    [Test]
    public void TagMode_ReadOnly_HidesClearButton()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Tag)
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ReadOnly, true));

        // Assert - Clear button should not exist when readonly
        cut.FindAll(".ir-date-picker__clear").Should().BeEmpty();
    }

    #endregion

    #region Opening and Closing Panel

    [Test]
    public void ClickingTrigger_OpensPanel()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        // Act
        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        cut.Find(".ir-date-picker__panel").Should().NotBeNull();
        cut.Find(".ir-date-picker__backdrop").Should().NotBeNull();
    }

    [Test]
    public void ReadOnlyMode_PreventsPanelOpening()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.ReadOnly, true));

        // Act
        cut.Find(".ir-date-picker__trigger").Click();

        // Assert - Panel should not open
        cut.FindAll(".ir-date-picker__panel").Should().BeEmpty();
    }

    [Test]
    public void ClickingBackdrop_ClosesPanel()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        cut.Find(".ir-date-picker__trigger").Click();
        cut.Find(".ir-date-picker__panel").Should().NotBeNull();

        // Act
        cut.Find(".ir-date-picker__backdrop").Click();

        // Assert
        cut.FindAll(".ir-date-picker__panel").Should().BeEmpty();
    }

    #endregion

    #region Presets

    [Test]
    public void OpenPanel_ShowsDefaultPresets()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        // Act
        cut.Find(".ir-date-picker__trigger").Click();

        // Assert - Default presets: Today, Tomorrow, Next Monday, In 1 week, In 1 month
        var presets = cut.FindAll(".ir-date-picker__preset");
        presets.Should().HaveCount(5);
        presets[0].TextContent.Should().Be("Today");
        presets[1].TextContent.Should().Be("Tomorrow");
    }

    [Test]
    public void CustomPresets_OverrideDefaultPresets()
    {
        // Arrange
        var customPresets = new List<DatePreset>
        {
            DatePreset.Today(),
            DatePreset.DaysFromNow(3, "In 3 days")
        };

        // Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Presets, customPresets));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        var presets = cut.FindAll(".ir-date-picker__preset");
        presets.Should().HaveCount(2);
        presets[0].TextContent.Should().Be("Today");
        presets[1].TextContent.Should().Be("In 3 days");
    }

    [Test]
    public async Task ClickingPreset_UpdatesValueAndClosesPanel()
    {
        // Arrange
        DateTime? capturedValue = null;
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => capturedValue = v)));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act - Click "Tomorrow" preset
        var tomorrowPreset = cut.FindAll(".ir-date-picker__preset")
            .First(p => p.TextContent == "Tomorrow");
        tomorrowPreset.Click();

        // Assert
        capturedValue.Should().Be(DateTime.Today.AddDays(1));
        cut.FindAll(".ir-date-picker__panel").Should().BeEmpty();
    }

    #endregion

    #region Calendar Navigation

    [Test]
    public void CalendarHeader_ShowsCurrentMonthYear()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        // Act
        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        cut.Find(".ir-date-picker__month-year").TextContent.Should().Be("June 2025");
    }

    [Test]
    public void PreviousMonthButton_NavigatesToPreviousMonth()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act
        cut.FindAll(".ir-date-picker__nav-btn")[0].Click();

        // Assert
        cut.Find(".ir-date-picker__month-year").TextContent.Should().Be("May 2025");
    }

    [Test]
    public void NextMonthButton_NavigatesToNextMonth()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act - Click second nav button (next month)
        cut.FindAll(".ir-date-picker__nav-btn")[1].Click();

        // Assert
        cut.Find(".ir-date-picker__month-year").TextContent.Should().Be("July 2025");
    }

    [Test]
    public void Calendar_RendersWeekdayHeaders()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        var weekdays = cut.Find(".ir-date-picker__weekdays");
        weekdays.TextContent.Should().Contain("Su");
        weekdays.TextContent.Should().Contain("Mo");
        weekdays.TextContent.Should().Contain("Fr");
    }

    [Test]
    public void Calendar_Renders42Days()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert - Calendar always renders 6 weeks (42 days) for consistent layout
        var days = cut.FindAll(".ir-date-picker__day");
        days.Should().HaveCount(42);
    }

    #endregion

    #region Calendar Date Selection

    [Test]
    public async Task ClickingCalendarDay_UpdatesValueAndClosesPanel()
    {
        // Arrange
        DateTime? capturedValue = null;
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => capturedValue = v)));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act - Find and click day 20 (which is in current month)
        var day20 = cut.FindAll(".ir-date-picker__day")
            .First(d => d.TextContent == "20" && !d.ClassList.Contains("ir-date-picker__day--other-month"));
        day20.Click();

        // Assert
        capturedValue.Should().Be(new DateTime(2025, 6, 20));
        cut.FindAll(".ir-date-picker__panel").Should().BeEmpty();
    }

    [Test]
    public void SelectedDate_HasSelectedClass()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        cut.Find(".ir-date-picker__day--selected").TextContent.Should().Be("15");
    }

    [Test]
    public void TodayDate_HasTodayClass()
    {
        // Arrange - Use today's date
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        cut.Find(".ir-date-picker__day--today").Should().NotBeNull();
    }

    #endregion

    #region Clear Functionality

    [Test]
    public async Task ClearButton_InPanel_SetsValueToNull()
    {
        // Arrange
        DateTime? capturedValue = DateTime.Today;
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => capturedValue = v)));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act - Click clear button in the input zone of panel
        cut.Find(".ir-date-picker__clear-input").Click();

        // Assert
        capturedValue.Should().BeNull();
    }

    [Test]
    public async Task ClearButton_OnTag_SetsValueToNull()
    {
        // Arrange
        DateTime? capturedValue = DateTime.Today;
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Tag)
            .Add(x => x.Value, DateTime.Today)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => capturedValue = v)));

        // Act - Click clear button on tag (panel is not open)
        cut.Find(".ir-date-picker__clear").Click();

        // Assert
        capturedValue.Should().BeNull();
    }

    [Test]
    public void ClearButton_InPanel_NotShownWhenNoValue()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        cut.Find(".ir-date-picker__trigger").Click();

        // Assert
        cut.FindAll(".ir-date-picker__clear-input").Should().BeEmpty();
    }

    #endregion

    #region Month/Year Selector

    [Test]
    public void ClickingMonthYearHeader_TogglesToMonthSelector()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        cut.Find(".ir-date-picker__trigger").Click();

        // Act
        cut.Find(".ir-date-picker__month-year").Click();

        // Assert - Month selector should be visible, calendar should be hidden
        cut.Find(".ir-date-picker__month-selector").Should().NotBeNull();
        cut.FindAll(".ir-date-picker__days").Should().BeEmpty();
    }

    [Test]
    public void MonthSelector_Shows12Months()
    {
        // Arrange
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today));

        cut.Find(".ir-date-picker__trigger").Click();
        cut.Find(".ir-date-picker__month-year").Click();

        // Assert
        var months = cut.FindAll(".ir-date-picker__month");
        months.Should().HaveCount(12);
        months[0].TextContent.Should().Be("Jan");
        months[11].TextContent.Should().Be("Dec");
    }

    [Test]
    public void MonthSelector_SelectingMonth_ReturnsToCalendar()
    {
        // Arrange
        var testDate = new DateTime(2025, 6, 15);
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        cut.Find(".ir-date-picker__trigger").Click();
        cut.Find(".ir-date-picker__month-year").Click();

        // Act - Click March
        cut.FindAll(".ir-date-picker__month")[2].Click();

        // Assert
        cut.FindAll(".ir-date-picker__month-selector").Should().BeEmpty();
        cut.Find(".ir-date-picker__month-year").TextContent.Should().Be("March 2025");
    }

    #endregion

    #region Display Formatting

    [Test]
    public void FormattedValue_Tomorrow_ShowsTomorrow()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today.AddDays(1)));

        // Assert
        cut.Find(".ir-date-picker__value").TextContent.Should().Be("Tomorrow");
    }

    [Test]
    public void FormattedValue_Yesterday_ShowsYesterday()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today.AddDays(-1)));

        // Assert
        cut.Find(".ir-date-picker__value").TextContent.Should().Be("Yesterday");
    }

    [Test]
    public void FormattedValue_NextWeek_ShowsDayName()
    {
        // Arrange - Pick a date 3 days from now (within next 7 days but not today/tomorrow)
        var testDate = DateTime.Today.AddDays(3);

        // Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        // Assert - Should show day name like "Friday"
        var expectedDayName = testDate.ToString("dddd");
        cut.Find(".ir-date-picker__value").TextContent.Should().Be(expectedDayName);
    }

    [Test]
    public void FormattedValue_ThisYear_ShowsMonthDay()
    {
        // Arrange - Use a date more than 7 days away but same year
        var testDate = DateTime.Today.AddDays(30);
        if (testDate.Year != DateTime.Today.Year)
        {
            testDate = new DateTime(DateTime.Today.Year, 1, 15);
        }

        // Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        // Assert - Should show format like "Jan 15"
        var expectedFormat = testDate.ToString("MMM d");
        cut.Find(".ir-date-picker__value").TextContent.Should().Be(expectedFormat);
    }

    [Test]
    public void FormattedValue_DifferentYear_ShowsFullDate()
    {
        // Arrange
        var testDate = new DateTime(2030, 12, 25);

        // Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, testDate));

        // Assert - Should show format like "Dec 25, 2030"
        cut.Find(".ir-date-picker__value").TextContent.Should().Be("Dec 25, 2030");
    }

    #endregion

    #region CSS Classes

    [Test]
    public void InputDisplayMode_HasCorrectClass()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input));

        // Assert
        cut.Find(".ir-date-picker--input").Should().NotBeNull();
    }

    [Test]
    public void TagDisplayMode_HasCorrectClass()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Tag));

        // Assert
        cut.Find(".ir-date-picker--tag").Should().NotBeNull();
    }

    [Test]
    public void TriggerWithNoValue_HasEmptyClass()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, (DateTime?)null));

        // Assert
        cut.Find(".ir-date-picker__trigger--empty").Should().NotBeNull();
    }

    [Test]
    public void TriggerWithValue_DoesNotHaveEmptyClass()
    {
        // Arrange & Act
        var cut = Render<IrDatePicker>(p => p
            .Add(x => x.DisplayMode, DatePickerDisplayMode.Input)
            .Add(x => x.Value, DateTime.Today));

        // Assert
        cut.FindAll(".ir-date-picker__trigger--empty").Should().BeEmpty();
    }

    #endregion
}
