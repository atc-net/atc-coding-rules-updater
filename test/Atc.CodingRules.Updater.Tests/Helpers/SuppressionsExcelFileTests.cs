namespace Atc.CodingRules.Updater.Tests.Helpers;

/// <summary>
/// Covers the Excel file written for <c>--temporary-suppression-as-excel</c>: a header row and
/// one row per suppressed code, read back with ClosedXML.
/// </summary>
public sealed class SuppressionsExcelFileTests
{
    private const string HelpLink = "https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1303";

    [Fact]
    public async Task CreateSuppressionsFileInTempPath_AsExcel_WritesHeaderRowAndOneRowPerCode()
    {
        // Arrange
        using var workspace = new TestWorkspace();
        var provider = new AnalyzerProviderBaseRuleData("Provider.A");
        provider.Rules.Add(new AnalyzerProviders.Models.Rule("CA1303", "Do not pass literals as localized parameters", HelpLink));
        var suppressionLines = TemporarySuppressionHelper.GetSuppressionLines(
            [provider],
            new Dictionary<string, int>(StringComparer.Ordinal) { ["CA1303"] = 3 });

        // Act
        await TemporarySuppressionHelper.CreateSuppressionsFileInTempPath(
            NullLogger.Instance,
            workspace.Root,
            temporarySuppressionAsExcel: true,
            suppressionLines);

        // Assert
        using var workbook = new XLWorkbook(Path.Combine(workspace.Root.FullName, "AtcCodingRulesSuppressions.xlsx"));
        var worksheet = workbook.Worksheet("Sheet 1");

        worksheet.Row(1).Cells(1, 4).Select(x => x.GetString())
            .Should().Equal("Code", "Occurrences", "Message", "HelpLink");
        worksheet.Cell(1, 1).Style.Fill.PatternType.Should().Be(XLFillPatternValues.Solid);
        worksheet.Cell(1, 1).Style.Fill.BackgroundColor.Color.ToArgb().Should().Be(XLColor.CornflowerBlue.Color.ToArgb());
        worksheet.Cell(2, 1).GetString().Should().Be("CA1303");
        worksheet.Cell(2, 2).GetValue<int>().Should().Be(3);
        worksheet.Cell(2, 3).GetString().Should().Be("Do not pass literals as localized parameters");
        worksheet.Cell(2, 4).GetString().Should().Be(HelpLink);
        worksheet.LastRowUsed()!.RowNumber().Should().Be(2);
    }
}