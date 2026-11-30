using ConsentService.Api.Domain;
using ConsentService.Api.Services;

namespace ConsentService.Api.Endpoints;

public sealed record SaveConsentRequest(Dictionary<ConsentCategory, bool> Categories);

public static class ConsentEndpoints
{
    public static void MapConsentEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/domains/{domainId}/consents")
            .RequireRateLimiting(RateLimiting.ConsentPolicy);

        group.MapGet("/{visitorId}", async (string domainId, string visitorId, ConsentDecisionService service, CancellationToken ct) =>
            await service.DecideAsync(domainId, visitorId, ct) is { } decision
                ? Results.Ok(decision)
                : Results.NotFound());

        group.MapPut("/{visitorId}", async (string domainId, string visitorId, SaveConsentRequest request, ConsentDecisionService service, CancellationToken ct) =>
            request.Categories is null
                ? Results.BadRequest("categories is required.")
                : await service.SaveAsync(domainId, visitorId, request.Categories, ct)
                    ? Results.NoContent()
                    : Results.NotFound());
    }
}
