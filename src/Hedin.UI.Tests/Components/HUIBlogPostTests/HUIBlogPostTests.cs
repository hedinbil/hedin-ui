using Bunit;
using Shouldly;
using Microsoft.AspNetCore.Components;
using Hedin.UI.Tests.Base;
using Hedin.UI.Internal;
using Microsoft.Extensions.DependencyInjection;

namespace Hedin.UI.Tests.Components.HUIBlogPostTests;

public class HUIBlogPostTests : UiTestBase
{
    private IRenderedComponent<HUIBlogPost> RenderComponentWithParams(
        string? header = "Test Header",
        string? subHeader = "Test SubHeader",
        string bodyText = "Test body text",
        RenderFragment? headerContent = null,
        string? imgSrc = null,
        string? imgAlt = null,
        bool imgLazyLoad = false,
        int maxBodyLength = 300,
        bool renderLinks = false)
    {
        return Render<HUIBlogPost>(parameters => parameters
            .Add(p => p.Header, header)
            .Add(p => p.SubHeader, subHeader)
            .Add(p => p.BodyText, bodyText)
            .Add(p => p.HeaderContent, headerContent)
            .Add(p => p.ImgSrc, imgSrc)
            .Add(p => p.ImgAlt, imgAlt)
            .Add(p => p.ImgLazyLoad, imgLazyLoad)
            .Add(p => p.MaxBodyLength, maxBodyLength)
            .Add(p => p.RenderLinks, renderLinks)
        );
    }

    [Fact]
    public void Renders_BlogPost_With_Required_Parameters()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        cut.Markup.ShouldContain("Test Header");
        cut.Markup.ShouldContain("Test SubHeader");
        cut.Markup.ShouldContain("Test body text");
    }

    [Fact]
    public void Renders_Header_With_H1_Typography()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var header = cut.Find("h1");
        header.ShouldNotBeNull();
        header.TextContent.ShouldContain("Test Header");
    }

    [Fact]
    public void Renders_SubHeader_With_H2_Typography()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var subHeader = cut.Find("h2");
        subHeader.ShouldNotBeNull();
        subHeader.TextContent.ShouldContain("Test SubHeader");
        subHeader.GetAttribute("class").ShouldContain("hui-text-semibold");
    }

    [Fact]
    public void Renders_HeaderContent_When_Provided()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(
            headerContent: builder => builder.AddContent(0, "Custom Header Content")
        );

        // Assert
        cut.Markup.ShouldContain("Custom Header Content");
    }

    [Fact]
    public void Renders_Image_When_ImgSrc_Provided()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(imgSrc: "/test-image.jpg", imgAlt: "Test Image");

        // Assert
        var image = cut.Find("img[src='/test-image.jpg']");
        image.ShouldNotBeNull();
        image.GetAttribute("alt").ShouldBe("Test Image");
        image.GetAttribute("style").ShouldContain("min-width: 100%");
        image.GetAttribute("style").ShouldContain("max-height:350px");
    }

    [Fact]
    public void Renders_Skeleton_When_ImgLazyLoad_True_And_No_ImgSrc()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(imgLazyLoad: true);

        // Assert
        cut.Find(".mud-skeleton").ShouldNotBeNull();
        cut.FindAll("img").Count.ShouldBe(0);
    }

    [Fact]
    public void Does_Not_Render_Image_Or_Skeleton_When_No_ImgSrc_And_ImgLazyLoad_False()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(imgLazyLoad: false);

        // Assert
        cut.FindAll("img").Count.ShouldBe(0);
        cut.FindAll(".mud-skeleton").Count.ShouldBe(0);
    }

    [Fact]
    public void Renders_BodyText_With_PreLine_Style()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var bodyText = cut.Find("p");
        bodyText.ShouldNotBeNull();
        bodyText.GetAttribute("style").ShouldContain("white-space: pre-line");
    }

    [Fact]
    public void Shows_ShowMore_Link_When_BodyText_Exceeds_MaxLength()
    {
        // Arrange
        var longBodyText = new string('a', 400); // 400 characters, exceeds default 300

        // Act
        var cut = RenderComponentWithParams(bodyText: longBodyText);

        // Assert
        cut.Markup.ShouldContain("Show More");
        cut.Find("a").ShouldNotBeNull();
    }

    [Fact]
    public void Does_Not_Show_ShowMore_Link_When_BodyText_Within_MaxLength()
    {
        // Arrange
        var shortBodyText = "Short text"; // Well within 300 character limit

        // Act
        var cut = RenderComponentWithParams(bodyText: shortBodyText);

        // Assert
        cut.Markup.ShouldNotContain("Show More");
        cut.FindAll("a").Count.ShouldBe(0);
    }

    [Fact]
    public void Truncates_BodyText_When_Exceeds_MaxLength()
    {
        // Arrange
        var longBodyText = new string('a', 400);
        var cut = RenderComponentWithParams(bodyText: longBodyText);

        // Act
        var bodyTextElement = cut.Find("p");

        // Assert
        bodyTextElement.TextContent.ShouldContain("...");
        bodyTextElement.TextContent.Length.ShouldBe(303); // 300 + "..."
    }

    [Fact]
    public void ShowMore_Click_Toggles_Between_Show_More_And_Less()
    {
        // Arrange
        var longBodyText = new string('a', 400);
        var cut = RenderComponentWithParams(bodyText: longBodyText);

        // Act & Assert - Initially shows "Show More"
        cut.Markup.ShouldContain("Show More");

        // Click to expand
        cut.Find("a").Click();
        cut.Markup.ShouldContain("Show Less");

        // Click to collapse
        cut.Find("a").Click();
        cut.Markup.ShouldContain("Show More");
    }

    [Fact]
    public void ShowMore_Click_Expands_And_Collapses_BodyText()
    {
        // Arrange
        var longBodyText = new string('a', 400);
        var cut = RenderComponentWithParams(bodyText: longBodyText);

        // Act & Assert - Initially truncated
        var bodyTextElement = cut.Find("p");
        bodyTextElement.TextContent.Length.ShouldBe(303); // 300 + "..."

        // Click to expand
        cut.Find("a").Click();
        bodyTextElement = cut.Find("p");
        bodyTextElement.TextContent.Length.ShouldBe(400); // Full text

        // Click to collapse
        cut.Find("a").Click();
        bodyTextElement = cut.Find("p");
        bodyTextElement.TextContent.Length.ShouldBe(303); // Truncated again
    }

    [Fact]
    public void Respects_Custom_MaxBodyLength()
    {
        // Arrange
        var customMaxLength = 100;
        var bodyText = new string('a', 150); // Exceeds custom max length

        // Act
        var cut = RenderComponentWithParams(bodyText: bodyText, maxBodyLength: customMaxLength);

        // Assert
        cut.Markup.ShouldContain("Show More");
        var bodyTextElement = cut.Find("p");
        bodyTextElement.TextContent.Length.ShouldBe(103); // 100 + "..."
    }

    [Fact]
    public void Renders_Divider_At_Bottom()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        cut.Find(".mud-divider").ShouldNotBeNull();
    }

    [Fact]
    public void Container_Has_Correct_Classes()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var container = cut.Find(".mud-container");
        container.GetAttribute("class").ShouldContain("pa-0");
        container.GetAttribute("class").ShouldContain("ma-0");
    }

    [Fact]
    public void Header_And_SubHeader_Have_Correct_Margins()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var header = cut.Find("h1");
        var subHeader = cut.Find("h2");
        
        header.GetAttribute("class").ShouldContain("mb-3");
        subHeader.GetAttribute("class").ShouldContain("mb-3");
    }

    [Fact]
    public void BodyText_Has_Correct_Margin()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams();

        // Assert
        var bodyText = cut.Find("p");
        bodyText.GetAttribute("class").ShouldContain("mb-3");
    }

    [Fact]
    public void ShowMore_Link_Has_Correct_Styling()
    {
        // Arrange
        var longBodyText = new string('a', 400);
        var cut = RenderComponentWithParams(bodyText: longBodyText);

        // Act
        var showMoreLink = cut.Find("a");

        // Assert
        showMoreLink.GetAttribute("class").ShouldContain("mb-3");
        showMoreLink.GetAttribute("class").ShouldContain("mud-link");
    }

    private static AngleSharp.Dom.IElement[] BodyLinks(IRenderedComponent<HUIBlogPost> cut) =>
        cut.Find("p").QuerySelectorAll("a").ToArray();

    [Fact]
    public void Does_Not_Render_Links_When_RenderLinks_False()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "Read [more](https://example.com) at https://example.com");

        // Assert
        BodyLinks(cut).ShouldBeEmpty();
        cut.Find("p").TextContent.ShouldBe("Read [more](https://example.com) at https://example.com");
    }

    [Fact]
    public void Renders_Labelled_Link_That_Opens_In_New_Tab()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "Read [the press room](https://example.com/press) now", renderLinks: true);

        // Assert
        var link = BodyLinks(cut).ShouldHaveSingleItem();
        link.TextContent.ShouldBe("the press room");
        link.GetAttribute("href").ShouldBe("https://example.com/press");
        link.GetAttribute("target").ShouldBe("_blank");
        link.GetAttribute("rel").ShouldBe("noopener noreferrer");
        link.GetAttribute("class").ShouldContain("mud-link-underline-always");
        cut.Find("p").TextContent.ShouldBe("Read the press room now");
    }

    [Fact]
    public void Renders_Bare_Url_As_Link()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "See https://example.com/a?b=c#/ for details", renderLinks: true);

        // Assert
        var link = BodyLinks(cut).ShouldHaveSingleItem();
        link.TextContent.ShouldBe("https://example.com/a?b=c#/");
        link.GetAttribute("href").ShouldBe("https://example.com/a?b=c#/");
        cut.Find("p").TextContent.ShouldBe("See https://example.com/a?b=c#/ for details");
    }

    [Theory]
    [InlineData("Visit https://example.com/x.", "https://example.com/x", ".")]
    [InlineData("Visit https://example.com/x, then", "https://example.com/x", ", then")]
    [InlineData("Visit https://example.com/x!?", "https://example.com/x", "!?")]
    [InlineData("(see https://example.com/x)", "https://example.com/x", ")")]
    [InlineData("Visit https://en.wikipedia.org/wiki/Foo_(bar).", "https://en.wikipedia.org/wiki/Foo_(bar)", ".")]
    public void Excludes_Trailing_Punctuation_And_Unmatched_Parenthesis_From_Bare_Url(string bodyText, string expectedUrl, string expectedTail)
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: bodyText, renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldHaveSingleItem().GetAttribute("href").ShouldBe(expectedUrl);
        cut.Find("p").TextContent.ShouldBe(bodyText);
        cut.Find("p").TextContent.ShouldEndWith(expectedUrl + expectedTail);
    }

    [Theory]
    [InlineData("[click](javascript:alert(1))")]
    [InlineData("[mail](mailto:someone@example.com)")]
    [InlineData("[relative](/some/page)")]
    [InlineData("[no scheme](www.example.com)")]
    [InlineData("javascript:alert(1)")]
    [InlineData("ftp://example.com/file")]
    [InlineData("https://")]
    [InlineData("[x](http:javascript:alert(1))")]
    [InlineData("[x](data:text/html,<script>alert(1)</script>)")]
    [InlineData("http://x\"onmouseover=alert(1)")]
    public void Keeps_Non_Http_Links_As_Plain_Text(string bodyText)
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: bodyText, renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldBeEmpty();
        cut.Find("p").TextContent.ShouldBe(bodyText);
    }

    [Fact]
    public void Links_Only_The_Bare_Url_In_A_Malformed_Labelled_Link()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "[broken](https://example.com", renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldHaveSingleItem().GetAttribute("href").ShouldBe("https://example.com/");
        cut.Find("p").TextContent.ShouldBe("[broken](https://example.com");
    }

    [Fact]
    public void Renders_Normalised_Url_As_Href()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: @"[x](https:/\example.com/a)", renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldHaveSingleItem().GetAttribute("href").ShouldBe("https://example.com/a");
    }

    [Fact]
    public void Uses_Url_As_Label_When_Label_Is_Empty()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "[](https://example.com)", renderLinks: true);

        // Assert
        var link = BodyLinks(cut).ShouldHaveSingleItem();
        link.TextContent.ShouldBe("https://example.com");
        link.GetAttribute("href").ShouldBe("https://example.com/");
    }

    [Fact]
    public void Escapes_Markup_In_Labels_And_Text()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "<b>bold</b> [<i>x</i>](https://example.com)", renderLinks: true);

        // Assert
        cut.Find("p").QuerySelectorAll("b, i").ShouldBeEmpty();
        cut.Find("p").TextContent.ShouldBe("<b>bold</b> <i>x</i>");
    }

    [Fact]
    public void Keeps_Line_Breaks_Around_Links()
    {
        // Arrange & Act
        var cut = RenderComponentWithParams(bodyText: "Line one\nhttps://example.com\nLine three", renderLinks: true);

        // Assert
        cut.Find("p").GetAttribute("style").ShouldContain("white-space: pre-line");
        cut.Find("p").TextContent.ShouldBe("Line one\nhttps://example.com\nLine three");
    }

    [Fact]
    public void Counts_Only_Visible_Characters_Towards_MaxBodyLength()
    {
        // Arrange
        var bodyText = "[short](https://example.com/" + new string('x', 200) + ")";

        // Act
        var cut = RenderComponentWithParams(bodyText: bodyText, maxBodyLength: 10, renderLinks: true);

        // Assert
        cut.Markup.ShouldNotContain("Show More");
        cut.Find("p").TextContent.ShouldBe("short");
    }

    [Fact]
    public void Keeps_Whole_Link_When_Truncation_Falls_Inside_It()
    {
        // Arrange
        var bodyText = "Hello [press room](https://example.com/press) and more text after the link";

        // Act
        var cut = RenderComponentWithParams(bodyText: bodyText, maxBodyLength: 10, renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldHaveSingleItem().TextContent.ShouldBe("press room");
        cut.Find("p").TextContent.ShouldBe("Hello press room...");
        cut.Markup.ShouldContain("Show More");
    }

    [Fact]
    public void Truncates_Plain_Text_Before_Link_On_Visible_Characters()
    {
        // Arrange
        var bodyText = new string('a', 20) + " https://example.com";

        // Act
        var cut = RenderComponentWithParams(bodyText: bodyText, maxBodyLength: 10, renderLinks: true);

        // Assert
        BodyLinks(cut).ShouldBeEmpty();
        cut.Find("p").TextContent.ShouldBe(new string('a', 10) + "...");
    }

    [Fact]
    public void ShowMore_Reveals_Links_After_Truncation()
    {
        // Arrange
        var bodyText = new string('a', 20) + " https://example.com/x end";
        var cut = RenderComponentWithParams(bodyText: bodyText, maxBodyLength: 10, renderLinks: true);

        // Act
        cut.Find("a").Click();

        // Assert
        BodyLinks(cut).ShouldHaveSingleItem().GetAttribute("href").ShouldBe("https://example.com/x");
        cut.Find("p").TextContent.ShouldBe(bodyText);
    }
}
