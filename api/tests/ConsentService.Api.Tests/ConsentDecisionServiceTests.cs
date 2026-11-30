using ConsentService.Api.Domain;
using ConsentService.Api.Services;
using ConsentService.Api.Tests.Fakes;

namespace ConsentService.Api.Tests;

public class ConsentDecisionServiceTests
{
    private const string Domain = InMemoryDomainConfigs.DomainId;

    private static ConsentRecord Record(string visitorId, string policyVersion = InMemoryDomainConfigs.PolicyVersion, bool marketing = true) => new()
    {
        DomainId = Domain,
        VisitorId = visitorId,
        PolicyVersion = policyVersion,
        RecordedAt = new DateTimeOffset(2026, 9, 1, 10, 0, 0, TimeSpan.Zero),
        Categories = new()
        {
            [ConsentCategory.Necessary] = true,
            [ConsentCategory.Preferences] = true,
            [ConsentCategory.Statistics] = true,
            [ConsentCategory.Marketing] = marketing,
        },
    };

    private static ConsentDecisionService CreateService(params ConsentRecord[] records) =>
        new(new InMemoryConsentStore(records), new InMemoryDomainConfigs());

    [Fact]
    public async Task Unknown_domain_returns_null()
    {
        Assert.Null(await CreateService().DecideAsync("unknown-domain", "visitor"));
    }

    [Fact]
    public async Task Visitor_without_consent_sees_banner_and_only_necessary_is_allowed()
    {
        var decision = (await CreateService().DecideAsync(Domain, "new-visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.NoConsent, decision.Reason);
        Assert.True(decision.Categories[ConsentCategory.Necessary]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Visitor_with_current_consent_does_not_see_banner()
    {
        var decision = (await CreateService(Record("visitor", marketing: false)).DecideAsync(Domain, "visitor"))!;

        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Visitor_is_asked_again_when_the_policy_changes()
    {
        var decision = (await CreateService(Record("visitor", policyVersion: "2024-10")).DecideAsync(Domain, "visitor"))!;

        Assert.True(decision.ShowBanner);
        Assert.Equal(BannerReason.PolicyChanged, decision.Reason);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Saving_consent_stores_the_visitors_choice()
    {
        var service = CreateService();

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
    }

    // Reproduces SP-1431.
    [Fact]
    public async Task Saving_without_a_category_withdraws_consent_for_it()
    {
        var service = CreateService(Record("visitor", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        Assert.False((await service.DecideAsync(Domain, "visitor"))!.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Rejecting_all_after_accepting_all_leaves_only_necessary_allowed()
    {
        var service = CreateService();
        await service.SaveAsync(Domain, "visitor", AllSetTo(true));

        await service.SaveAsync(Domain, "visitor", AllSetTo(false));

        AssertOnlyNecessaryAllowed((await service.DecideAsync(Domain, "visitor"))!);
    }

    [Fact]
    public async Task Saving_under_a_new_policy_does_not_keep_categories_granted_under_the_old_one()
    {
        var service = CreateService(Record("visitor", policyVersion: "2024-10", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
        Assert.False(decision.Categories[ConsentCategory.Preferences]);
        Assert.False(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Saving_empty_choices_leaves_only_necessary_allowed()
    {
        var service = CreateService(Record("visitor", marketing: true));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool>());

        AssertOnlyNecessaryAllowed((await service.DecideAsync(Domain, "visitor"))!);
    }

    [Fact]
    public async Task Necessary_is_always_stored_as_granted()
    {
        var service = CreateService();

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Necessary] = false });

        Assert.True((await service.DecideAsync(Domain, "visitor"))!.Categories[ConsentCategory.Necessary]);
    }

    private static Dictionary<ConsentCategory, bool> AllSetTo(bool granted) =>
        Enum.GetValues<ConsentCategory>().ToDictionary(c => c, _ => granted);

    private static void AssertOnlyNecessaryAllowed(ConsentDecision decision)
    {
        Assert.False(decision.ShowBanner);
        foreach (var category in Enum.GetValues<ConsentCategory>())
        {
            Assert.Equal(category == ConsentCategory.Necessary, decision.Categories[category]);
        }
    }
}
