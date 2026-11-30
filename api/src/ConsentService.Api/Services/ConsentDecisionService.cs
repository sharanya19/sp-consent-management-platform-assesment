using ConsentService.Api.Data;
using ConsentService.Api.Domain;

namespace ConsentService.Api.Services;

public sealed class ConsentDecisionService(IConsentStore consents, IDomainConfigs domains)
{
    /// <summary>Works out whether to show the banner and which categories are allowed. Null if the domain is unknown.</summary>
    public async Task<ConsentDecision?> DecideAsync(string domainId, string visitorId, CancellationToken ct = default)
    {
        var domain = await domains.FindAsync(domainId, ct);
        if (domain is null)
        {
            return null;
        }

        var record = await consents.FindAsync(domainId, visitorId, ct);
        if (record is null)
        {
            return ConsentDecision.NecessaryOnly(BannerReason.NoConsent);
        }

        if (record.PolicyVersion != domain.PolicyVersion)
        {
            return ConsentDecision.NecessaryOnly(BannerReason.PolicyChanged);
        }

        var categories = new Dictionary<ConsentCategory, bool>(record.Categories)
        {
            [ConsentCategory.Necessary] = true,
        };
        return new ConsentDecision(false, BannerReason.None, categories);
    }

    /// <summary>
    /// Stores the visitor's choice, replacing any earlier one. A category missing from
    /// <paramref name="choices"/> is treated as not granted, so visitors can withdraw consent.
    /// Returns false if the domain is unknown.
    /// </summary>
    public async Task<bool> SaveAsync(
        string domainId,
        string visitorId,
        IReadOnlyDictionary<ConsentCategory, bool>? choices,
        CancellationToken ct = default)
    {
        var domain = await domains.FindAsync(domainId, ct);
        if (domain is null)
        {
            return false;
        }

        // Build from the known categories only, so nothing unexpected in the request is stored.
        var categories = Enum.GetValues<ConsentCategory>().ToDictionary(
            category => category,
            category => choices is not null && choices.TryGetValue(category, out var granted) && granted);

        categories[ConsentCategory.Necessary] = true;

        await consents.UpsertAsync(new ConsentRecord
        {
            DomainId = domainId,
            VisitorId = visitorId,
            Categories = categories,
            PolicyVersion = domain.PolicyVersion,
            RecordedAt = DateTimeOffset.UtcNow,
        }, ct);
        return true;
    }
}
