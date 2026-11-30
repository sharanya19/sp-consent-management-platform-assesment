namespace ConsentService.Api.Domain;

public enum ConsentCategory
{
    Necessary,
    Preferences,
    Statistics,
    Marketing,
}

public enum BannerReason
{
    None,
    NoConsent,
    PolicyChanged,

    /// <summary>The visitor's consent is too old (or has no date) and must be renewed.</summary>
    ConsentExpired,
}

public sealed class ConsentRecord
{
    public required string DomainId { get; init; }
    public required string VisitorId { get; init; }
    public required Dictionary<ConsentCategory, bool> Categories { get; init; }

    /// <summary>The cookie policy version the visitor agreed to.</summary>
    public required string PolicyVersion { get; init; }

    /// <summary>When the visitor made this choice. Null for records imported from the v1 platform.</summary>
    public DateTimeOffset? RecordedAt { get; init; }

    public string Source { get; init; } = "banner";
}

public sealed record DomainConfig(string DomainId, string DisplayName, string PolicyVersion);

public sealed record ConsentDecision(
    bool ShowBanner,
    BannerReason Reason,
    IReadOnlyDictionary<ConsentCategory, bool> Categories)
{
    public static ConsentDecision NecessaryOnly(BannerReason reason) =>
        new(true, reason, Enum.GetValues<ConsentCategory>().ToDictionary(c => c, c => c == ConsentCategory.Necessary));
}
