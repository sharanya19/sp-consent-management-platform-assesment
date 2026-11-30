using ConsentService.Api.Domain;
using ConsentService.Api.Services;
using ConsentService.Api.Tests.Fakes;

namespace ConsentService.Api.Tests;

public class ConsentDecisionServiceTests
{
    private const string Domain = InMemoryDomainConfigs.DomainId;

    private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static ConsentRecord Record(
        string visitorId,
        string policyVersion = InMemoryDomainConfigs.PolicyVersion,
        bool marketing = true,
        DateTimeOffset? recordedAt = null,
        bool undated = false) => new()
    {
        DomainId = Domain,
        VisitorId = visitorId,
        PolicyVersion = policyVersion,
        RecordedAt = undated ? null : recordedAt ?? Now.AddMonths(-3),
        Categories = new()
        {
            [ConsentCategory.Necessary] = true,
            [ConsentCategory.Preferences] = true,
            [ConsentCategory.Statistics] = true,
            [ConsentCategory.Marketing] = marketing,
        },
    };

    private static ConsentDecisionService CreateService(params ConsentRecord[] records) =>
        CreateService(new FakeClock(Now), records);

    private static ConsentDecisionService CreateService(FakeClock clock, params ConsentRecord[] records) =>
        new(new InMemoryConsentStore(records), new InMemoryDomainConfigs(), clock);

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

    // SP-1423: consent is renewed after 12 calendar months.

    [Fact]
    public async Task Consent_just_under_a_year_old_is_still_used()
    {
        var service = CreateService(Record("visitor", marketing: true, recordedAt: Now.AddMonths(-12).AddDays(1)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        Assert.False(decision.ShowBanner);
        Assert.Equal(BannerReason.None, decision.Reason);
        Assert.True(decision.Categories[ConsentCategory.Marketing]);
    }

    [Fact]
    public async Task Consent_exactly_a_year_old_is_asked_for_again()
    {
        var service = CreateService(Record("visitor", marketing: true, recordedAt: Now.AddMonths(-12)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        AssertAskedAgain(decision, BannerReason.ConsentExpired);
    }

    [Fact]
    public async Task Consent_older_than_a_year_is_asked_for_again_and_only_necessary_is_allowed()
    {
        // Same as the seeded visitor-2025, which granted Marketing.
        var service = CreateService(Record("visitor", marketing: true, recordedAt: new DateTimeOffset(2025, 5, 20, 17, 40, 0, TimeSpan.Zero)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        AssertAskedAgain(decision, BannerReason.ConsentExpired);
    }

    [Fact]
    public async Task Consent_without_a_date_is_asked_for_again()
    {
        var service = CreateService(Record("visitor", undated: true));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        AssertAskedAgain(decision, BannerReason.ConsentExpired);
    }

    [Fact]
    public async Task Policy_change_takes_priority_over_expiry()
    {
        var service = CreateService(Record("visitor", policyVersion: "2024-10", recordedAt: Now.AddMonths(-18)));

        var decision = (await service.DecideAsync(Domain, "visitor"))!;

        AssertAskedAgain(decision, BannerReason.PolicyChanged);
    }

    [Fact]
    public async Task Choosing_again_after_expiry_hides_the_banner()
    {
        var service = CreateService(Record("visitor", recordedAt: Now.AddMonths(-18)));

        await service.SaveAsync(Domain, "visitor", new Dictionary<ConsentCategory, bool> { [ConsentCategory.Statistics] = true });

        var decision = (await service.DecideAsync(Domain, "visitor"))!;
        Assert.False(decision.ShowBanner);
        Assert.True(decision.Categories[ConsentCategory.Statistics]);
    }

    [Fact]
    public async Task Leap_day_consent_expires_on_28_february_the_next_year()
    {
        var leapDay = new DateTimeOffset(2024, 2, 29, 0, 0, 0, TimeSpan.Zero);
        var record = Record("visitor", recordedAt: leapDay);

        var dayBefore = (await CreateService(new FakeClock(new DateTimeOffset(2025, 2, 27, 23, 59, 59, TimeSpan.Zero)), record).DecideAsync(Domain, "visitor"))!;
        var onTheDay = (await CreateService(new FakeClock(new DateTimeOffset(2025, 2, 28, 0, 0, 0, TimeSpan.Zero)), record).DecideAsync(Domain, "visitor"))!;

        Assert.False(dayBefore.ShowBanner);
        AssertAskedAgain(onTheDay, BannerReason.ConsentExpired);
    }

    private static void AssertAskedAgain(ConsentDecision decision, BannerReason reason)
    {
        Assert.True(decision.ShowBanner);
        Assert.Equal(reason, decision.Reason);
        foreach (var category in Enum.GetValues<ConsentCategory>())
        {
            Assert.Equal(category == ConsentCategory.Necessary, decision.Categories[category]);
        }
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
