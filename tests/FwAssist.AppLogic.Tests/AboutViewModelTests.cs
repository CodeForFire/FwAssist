using FwAssist.AppLogic.Licences;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.AppLogic.Tests;

public class AboutViewModelTests
{
    private const string Failed = "Link konnte nicht geöffnet werden.";

    private readonly FakeExternalLinks _links = new();

    private AboutViewModel About() => new(_links, "1.2.3");

    [Fact]
    public void Shows_the_version_it_was_given() =>
        Assert.Equal("1.2.3", About().VersionText);

    [Fact]
    public void The_link_opens_the_projects_repository()
    {
        var about = About();

        about.OpenRepositoryCommand.Execute(null);

        Assert.Equal(new Uri("https://www.github.com/codeforfire/FwAssist"), Assert.Single(_links.Opened));
        Assert.Null(about.Error);
    }

    [Fact]
    public void A_link_the_platform_cannot_open_says_so()
    {
        _links.Refuse = true;
        var about = About();

        about.OpenRepositoryCommand.Execute(null);

        Assert.Equal(Failed, about.Error);
    }

    [Fact]
    public void A_later_success_clears_the_failure()
    {
        _links.Refuse = true;
        var about = About();
        about.OpenRepositoryCommand.Execute(null);

        _links.Refuse = false;
        about.OpenRepositoryCommand.Execute(null);

        Assert.Null(about.Error);
    }

    [Fact]
    public void An_address_that_is_not_http_never_reaches_the_platform()
    {
        var about = new AboutViewModel(_links, "1.2.3") { RepositoryText = "intent://example.com#Intent;scheme=https;end" };

        about.OpenRepositoryCommand.Execute(null);

        Assert.Empty(_links.Opened);
        Assert.Equal(Failed, about.Error);
    }

    [Fact]
    public void The_privacy_link_opens_the_privacy_policy()
    {
        var about = About();

        about.OpenPrivacyPolicyCommand.Execute(null);

        Assert.Equal(new Uri("https://codeforfire.github.io/fwassist/datenschutz/"), Assert.Single(_links.Opened));
        Assert.Null(about.Error);
    }

    [Fact]
    public void A_privacy_link_the_platform_cannot_open_says_so()
    {
        _links.Refuse = true;
        var about = About();

        about.OpenPrivacyPolicyCommand.Execute(null);

        Assert.Equal(Failed, about.Error);
    }

    [Fact]
    public void A_privacy_address_that_is_not_http_never_reaches_the_platform()
    {
        var about = new AboutViewModel(_links, "1.2.3") { PrivacyPolicyText = "javascript:alert(1)" };

        about.OpenPrivacyPolicyCommand.Execute(null);

        Assert.Empty(_links.Opened);
        Assert.Equal(Failed, about.Error);
    }

    [Fact]
    public void A_null_version_is_refused() =>
        Assert.Throws<ArgumentNullException>(() => new AboutViewModel(_links, null!));

    [Fact]
    public void Null_links_are_refused() =>
        Assert.Throws<ArgumentNullException>(() => new AboutViewModel(null!, "1.2.3"));

    [Fact]
    public void The_licences_are_folded_and_list_every_component_fwassist_first()
    {
        var about = About();

        Assert.False(about.ShowLicences);
        Assert.Equal(ThirdPartyLicences.Components.Select(c => c.Name), about.Licences.Select(l => l.Name));
        Assert.Equal(ThirdPartyLicences.Components.Select(c => c.Licence), about.Licences.Select(l => l.Licence));
        Assert.Equal("FwAssist", about.Licences[0].Name);
        Assert.Equal(["LICENSE"], about.Licences[0].Documents.Select(d => d.Title));
    }

    [Fact]
    public void A_licence_text_is_read_when_first_opened_and_kept_when_folded()
    {
        var document = About().Licences[0].Documents[0];
        Assert.False(document.IsOpen);
        Assert.Equal(string.Empty, document.Text);

        document.IsOpen = true;

        Assert.Equal(ThirdPartyLicences.Read(ThirdPartyLicences.Components[0].Documents[0]), document.Text);
        Assert.Contains("Permission is hereby granted, free of charge", document.Text, StringComparison.Ordinal);
        document.IsOpen = false;
        Assert.NotEmpty(document.Text);
    }

    [Fact]
    public void A_missing_licence_text_says_which()
    {
        var error = Assert.Throws<InvalidOperationException>(() => ThirdPartyLicences.Read(new LicenceDocument("X", "Missing.txt")));

        Assert.Equal("The licence text Missing.txt is not embedded.", error.Message);
    }
}
