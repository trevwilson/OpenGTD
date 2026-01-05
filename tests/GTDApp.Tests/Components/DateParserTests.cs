using GTDApp.Web.Components.IR;

namespace GTDApp.Tests.Components;

/// <summary>
/// Unit tests for DateParser - flexible date string parsing.
/// </summary>
public class DateParserTests
{
    #region ISO Format (YYYY-MM-DD)

    [Test]
    public void TryParse_IsoFormat_ParsesCorrectly()
    {
        var result = DateParser.TryParse("2026-01-15");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_IsoFormat_WithSingleDigitMonthAndDay_ParsesCorrectly()
    {
        var result = DateParser.TryParse("2026-1-5");

        result.Should().Be(new DateTime(2026, 1, 5));
    }

    [Test]
    public void TryParse_IsoFormat_December31_ParsesCorrectly()
    {
        var result = DateParser.TryParse("2025-12-31");

        result.Should().Be(new DateTime(2025, 12, 31));
    }

    #endregion

    #region Slash With Year (M/D/YY or M/D/YYYY)

    [Test]
    public void TryParse_SlashWithTwoDigitYear_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1/15/26");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_SlashWithFourDigitYear_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1/15/2026");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_SlashWithLeadingZeros_ParsesCorrectly()
    {
        var result = DateParser.TryParse("01/05/2026");

        result.Should().Be(new DateTime(2026, 1, 5));
    }

    [Test]
    public void TryParse_SlashWithYear_December_ParsesCorrectly()
    {
        var result = DateParser.TryParse("12/25/2025");

        result.Should().Be(new DateTime(2025, 12, 25));
    }

    #endregion

    #region Dash With Year (M-D-YY or M-D-YYYY)

    [Test]
    public void TryParse_DashWithTwoDigitYear_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1-15-26");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_DashWithFourDigitYear_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1-15-2026");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_DashWithLeadingZeros_ParsesCorrectly()
    {
        var result = DateParser.TryParse("01-05-2026");

        result.Should().Be(new DateTime(2026, 1, 5));
    }

    #endregion

    #region Slash Without Year (M/D)

    [Test]
    public void TryParse_SlashNoYear_FutureDate_UsesCurrentYear()
    {
        // A date far enough in the future that it won't pass for a while
        var farFutureDate = DateTime.Today.AddMonths(6);
        var input = $"{farFutureDate.Month}/{farFutureDate.Day}";

        var result = DateParser.TryParse(input);

        result.Should().Be(new DateTime(DateTime.Today.Year, farFutureDate.Month, farFutureDate.Day));
    }

    [Test]
    public void TryParse_SlashNoYear_ParsesMonthAndDay()
    {
        // Use December 25 which is typically in the future for most of the year
        var result = DateParser.TryParse("12/25");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(12);
        result!.Value.Day.Should().Be(25);
    }

    #endregion

    #region Dash Without Year (M-D)

    [Test]
    public void TryParse_DashNoYear_ParsesMonthAndDay()
    {
        // Use December 25 which is typically in the future for most of the year
        var result = DateParser.TryParse("12-25");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(12);
        result!.Value.Day.Should().Be(25);
    }

    [Test]
    public void TryParse_DashNoYear_SingleDigits_ParsesCorrectly()
    {
        var result = DateParser.TryParse("6-5");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(6);
        result!.Value.Day.Should().Be(5);
    }

    #endregion

    #region Month Name Formats

    [Test]
    public void TryParse_AbbreviatedMonthSpace_ParsesCorrectly()
    {
        var result = DateParser.TryParse("Jan 15");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    public void TryParse_FullMonthSpace_ParsesCorrectly()
    {
        var result = DateParser.TryParse("January 15");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    public void TryParse_DaySpaceAbbreviatedMonth_ParsesCorrectly()
    {
        var result = DateParser.TryParse("15 Jan");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    public void TryParse_DaySpaceFullMonth_ParsesCorrectly()
    {
        var result = DateParser.TryParse("15 January");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    public void TryParse_MonthNameCaseInsensitive_ParsesCorrectly()
    {
        var result = DateParser.TryParse("JANUARY 15");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    public void TryParse_MonthNameMixedCase_ParsesCorrectly()
    {
        var result = DateParser.TryParse("jAnUaRy 15");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    [Test]
    [Arguments("Feb 28", 2, 28)]
    [Arguments("Mar 1", 3, 1)]
    [Arguments("Apr 30", 4, 30)]
    [Arguments("May 15", 5, 15)]
    [Arguments("Jun 30", 6, 30)]
    [Arguments("Jul 4", 7, 4)]
    [Arguments("Aug 15", 8, 15)]
    [Arguments("Sep 21", 9, 21)]
    [Arguments("Oct 31", 10, 31)]
    [Arguments("Nov 25", 11, 25)]
    [Arguments("Dec 25", 12, 25)]
    public void TryParse_AllMonthAbbreviations_ParseCorrectly(string input, int expectedMonth, int expectedDay)
    {
        var result = DateParser.TryParse(input);

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(expectedMonth);
        result!.Value.Day.Should().Be(expectedDay);
    }

    #endregion

    #region Invalid Inputs

    [Test]
    public void TryParse_EmptyString_ReturnsNull()
    {
        var result = DateParser.TryParse("");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_Null_ReturnsNull()
    {
        var result = DateParser.TryParse(null);

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_WhitespaceOnly_ReturnsNull()
    {
        var result = DateParser.TryParse("   ");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_Gibberish_ReturnsNull()
    {
        var result = DateParser.TryParse("not a date at all");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_RandomText_ReturnsNull()
    {
        var result = DateParser.TryParse("xyz123");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_PartialDate_ReturnsNull()
    {
        var result = DateParser.TryParse("January");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_NumberOnly_ReturnsNull()
    {
        var result = DateParser.TryParse("15");

        result.Should().BeNull();
    }

    #endregion

    #region Invalid Dates

    [Test]
    public void TryParse_February30_ReturnsNull()
    {
        var result = DateParser.TryParse("2/30");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_February30WithYear_ReturnsNull()
    {
        var result = DateParser.TryParse("2/30/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_April31_ReturnsNull()
    {
        var result = DateParser.TryParse("4/31/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_InvalidMonth13_ReturnsNull()
    {
        var result = DateParser.TryParse("13/15/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_InvalidDay32_ReturnsNull()
    {
        var result = DateParser.TryParse("1/32/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_ZeroMonth_ReturnsNull()
    {
        var result = DateParser.TryParse("0/15/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_ZeroDay_ReturnsNull()
    {
        var result = DateParser.TryParse("1/0/2026");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_Feb29NonLeapYear_ReturnsNull()
    {
        // 2025 is not a leap year
        var result = DateParser.TryParse("2/29/2025");

        result.Should().BeNull();
    }

    [Test]
    public void TryParse_Feb29LeapYear_ParsesCorrectly()
    {
        // 2024 is a leap year
        var result = DateParser.TryParse("2/29/2024");

        result.Should().Be(new DateTime(2024, 2, 29));
    }

    #endregion

    #region Smart Year Rollover

    [Test]
    public void TryParse_DateWithoutYear_TodaysDate_ReturnsToday()
    {
        var today = DateTime.Today;
        var input = $"{today.Month}/{today.Day}";

        var result = DateParser.TryParse(input);

        // Today should return this year (it hasn't passed yet - it's today)
        result.Should().Be(today);
    }

    [Test]
    public void TryParse_DateWithoutYear_Yesterday_RollsToNextYear()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        var input = $"{yesterday.Month}/{yesterday.Day}";

        var result = DateParser.TryParse(input);

        // Yesterday's date should roll to next year
        result.Should().Be(new DateTime(DateTime.Today.Year + 1, yesterday.Month, yesterday.Day));
    }

    [Test]
    public void TryParse_DateWithoutYear_Tomorrow_UsesCurrentYear()
    {
        var tomorrow = DateTime.Today.AddDays(1);
        var input = $"{tomorrow.Month}/{tomorrow.Day}";

        var result = DateParser.TryParse(input);

        // Tomorrow should use this year
        result.Should().Be(tomorrow);
    }

    [Test]
    public void TryParse_MonthNameFormat_PastDate_RollsToNextYear()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        var monthName = yesterday.ToString("MMM");
        var input = $"{monthName} {yesterday.Day}";

        var result = DateParser.TryParse(input);

        // Past date should roll to next year
        result!.Value.Year.Should().Be(DateTime.Today.Year + 1);
        result!.Value.Month.Should().Be(yesterday.Month);
        result!.Value.Day.Should().Be(yesterday.Day);
    }

    [Test]
    public void TryParse_DashNoYear_PastDate_RollsToNextYear()
    {
        var yesterday = DateTime.Today.AddDays(-1);
        var input = $"{yesterday.Month}-{yesterday.Day}";

        var result = DateParser.TryParse(input);

        // Past date should roll to next year
        result.Should().Be(new DateTime(DateTime.Today.Year + 1, yesterday.Month, yesterday.Day));
    }

    #endregion

    #region Whitespace Handling

    [Test]
    public void TryParse_LeadingWhitespace_TrimsAndParses()
    {
        var result = DateParser.TryParse("  2026-01-15");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_TrailingWhitespace_TrimsAndParses()
    {
        var result = DateParser.TryParse("2026-01-15  ");

        result.Should().Be(new DateTime(2026, 1, 15));
    }

    [Test]
    public void TryParse_SurroundingWhitespace_TrimsAndParses()
    {
        var result = DateParser.TryParse("  Jan 15  ");

        result.Should().NotBeNull();
        result!.Value.Month.Should().Be(1);
        result!.Value.Day.Should().Be(15);
    }

    #endregion

    #region Edge Cases

    [Test]
    public void TryParse_Year2000_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1/1/00");

        result.Should().Be(new DateTime(2000, 1, 1));
    }

    [Test]
    public void TryParse_Year2099_ParsesCorrectly()
    {
        var result = DateParser.TryParse("12/31/99");

        result.Should().Be(new DateTime(2099, 12, 31));
    }

    [Test]
    public void TryParse_IsoFormatYear9999_ParsesCorrectly()
    {
        var result = DateParser.TryParse("9999-12-31");

        result.Should().Be(new DateTime(9999, 12, 31));
    }

    [Test]
    public void TryParse_SingleDigitMonthAndDay_WithSlash_ParsesCorrectly()
    {
        var result = DateParser.TryParse("1/5/2026");

        result.Should().Be(new DateTime(2026, 1, 5));
    }

    #endregion
}
