using Crab.Web.Components.Pages;

namespace Crab.Web.Tests;

public sealed class DisplayLabelTests
{
    [Theory]
    [InlineData("TermDeposit", "Term deposit")]
    [InlineData("Insurance", "Insurance")]
    [InlineData("Home loan", "Home loan")]
    [InlineData("", "")]
    public void Crm_enum_names_read_as_sentence_case(string label, string expected) =>
        Assert.Equal(expected, RelationshipInsights.DisplayLabel(label));
}
