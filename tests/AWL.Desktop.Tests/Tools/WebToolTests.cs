using AWL.Desktop.Tools;

namespace AWL.Desktop.Tests.Tools;

public sealed class WebToolTests
{
    [Theory]
    [InlineData("https://ahdude00.github.io/pdfBrennt/", true)]
    [InlineData("https://ahdude00.github.io/pdfBrennt/index.html", true)]
    [InlineData("https://ahdude00.github.io/other/", false)]
    [InlineData("https://example.org/pdfBrennt/", false)]
    [InlineData("file:///C:/document.txt", false)]
    public void Embedded_navigation_stays_within_the_catalog_entry(string address, bool allowed)
    {
        var tool = WebTool.LoadCatalog().Single(item => item.Name == "PDF Brennt");
        tool.AllowsNavigation(address).ShouldBe(allowed);
    }
}
