using Web.App.Rendering;

namespace Web.Tests;

public class MarkdownRendererTests
{
    [Fact]
    public void RendersBoldListsAndTables()
    {
        var html = MarkdownRenderer.ToHtml("**ok**\n\n- uno\n- due\n\n| a | b |\n|---|---|\n| 1 | 2 |");

        Assert.Contains("<strong>ok</strong>", html);
        Assert.Contains("<li>uno</li>", html);
        Assert.Contains("<table>", html);
    }

    [Fact]
    public void RawHtmlFromTheModelIsNotPassedThrough()
    {
        var html = MarkdownRenderer.ToHtml("ciao <script>alert(1)</script> <img src=x onerror=alert(1)>");

        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<img", html);
    }

    [Theory]
    [InlineData("[x](javascript:alert(1))")]
    [InlineData("[x](JaVaScRiPt:alert(1))")]
    [InlineData("[x](data:text/html;base64,AAAA)")]
    public void DangerousLinkSchemesAreNeutralised(string markdown)
    {
        var html = MarkdownRenderer.ToHtml(markdown);

        Assert.DoesNotContain("javascript:", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("data:", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("href=\"#\"", html);
    }

    [Fact]
    public void OrdinaryLinksSurvive()
    {
        Assert.Contains("href=\"https://example.com/\"", MarkdownRenderer.ToHtml("[sito](https://example.com/)"));
    }
}
