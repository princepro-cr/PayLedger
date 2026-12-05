using Bunit;
using PayLedger.Web.Components.Shared;
using Shouldly;

namespace PayLedger.Web.Tests.Components;

// bUnit renders a Blazor component in memory (no browser, no server)
// so we can check the HTML it produces and click its buttons.
public class SharedComponentTests : BunitContext
{
    // ----- AmountText -----

    [Fact]
    public void AmountText_money_in_is_green_with_a_plus()
    {
        var cut = Render<AmountText>(p => p
            .Add(c => c.Cents, 15_000)
            .Add(c => c.Signed, true));

        var span = cut.Find("span");
        span.TextContent.ShouldBe("+ R 150.00");
        span.ClassList.ShouldContain("pl-in");
    }

    [Fact]
    public void AmountText_money_out_is_red_with_a_minus()
    {
        var cut = Render<AmountText>(p => p
            .Add(c => c.Cents, -80_000)
            .Add(c => c.Signed, true));

        var span = cut.Find("span");
        span.TextContent.ShouldBe("− R 800.00");
        span.ClassList.ShouldContain("pl-out");
    }

    [Fact]
    public void AmountText_zero_has_no_colour()
    {
        var cut = Render<AmountText>(p => p
            .Add(c => c.Cents, 0)
            .Add(c => c.Signed, true));

        var span = cut.Find("span");
        span.TextContent.ShouldBe("R 0.00");
        span.ClassList.ShouldNotContain("pl-in");
        span.ClassList.ShouldNotContain("pl-out");
    }

    // ----- TypePill -----

    [Theory]
    [InlineData("TopUp", "Top-up", "pl-pill-topup")]
    [InlineData("TransferIn", "Incoming", "pl-pill-in")]
    [InlineData("TransferOut", "Outgoing", "pl-pill-out")]
    public void TypePill_turns_api_type_into_a_friendly_label(string type, string label, string css)
    {
        var cut = Render<TypePill>(p => p.Add(c => c.Type, type));

        var pill = cut.Find("span");
        pill.TextContent.ShouldBe(label);
        pill.ClassList.ShouldContain(css);
    }

    // ----- Pager -----

    [Fact]
    public void Pager_on_first_page_disables_previous()
    {
        var cut = Render<Pager>(p => p
            .Add(c => c.Page, 1)
            .Add(c => c.PageSize, 10)
            .Add(c => c.TotalCount, 23));

        cut.Find("span").TextContent.ShouldBe("Showing 1–10 of 23");
        var buttons = cut.FindAll("button");
        buttons[0].HasAttribute("disabled").ShouldBeTrue();    // Previous
        buttons[1].HasAttribute("disabled").ShouldBeFalse();   // Next
    }

    [Fact]
    public void Pager_on_last_page_disables_next()
    {
        var cut = Render<Pager>(p => p
            .Add(c => c.Page, 3)
            .Add(c => c.PageSize, 10)
            .Add(c => c.TotalCount, 23));

        cut.Find("span").TextContent.ShouldBe("Showing 21–23 of 23");
        cut.FindAll("button")[1].HasAttribute("disabled").ShouldBeTrue();
    }

    [Fact]
    public void Pager_next_asks_for_the_next_page()
    {
        var requestedPage = 0;
        var cut = Render<Pager>(p => p
            .Add(c => c.Page, 1)
            .Add(c => c.PageSize, 10)
            .Add(c => c.TotalCount, 23)
            .Add(c => c.PageChanged, page => requestedPage = page));

        cut.FindAll("button")[1].Click();   // Next

        requestedPage.ShouldBe(2);
    }
}
