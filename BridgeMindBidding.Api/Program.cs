using System.Text.Json;
using BridgeBidding;
using BridgeMindBidding.Api;

const string DefaultBidSystem = "TwoOverOneGameForce";

var builder = WebApplication.CreateBuilder(args);

// A container platform (Coolify, Docker, ECS) usually supplies the binding through
// ASPNETCORE_URLS or --urls; only fall back to PORT/8080 when nothing is configured.
if (string.IsNullOrWhiteSpace(ReadConfiguredUrls(builder)))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{ResolvePort()}");
}

var app = builder.Build();

app.MapGet("/health", () => Results.Json(new HealthResponse("ok")));

// Machine-readable vocabulary for callers (Greta's system picker, the Live Coach).  Every
// value is derived from BridgeBidding.BiddingIdentifiers - the same registry POST /suggest-bid
// validates against - so a front end that renders this list cannot advertise an identifier the
// engine would refuse, nor hide a gap the engine falls through.  Read-only and additive: it
// changes nothing about how /suggest-bid behaves.
app.MapGet("/bidding-options", () => Results.Json(BiddingOptionsResponse.Build()));

app.MapPost("/suggest-bid", async (HttpRequest request) =>
{
    SuggestBidRequest? payload;
    try
    {
        payload = await request.ReadFromJsonAsync<SuggestBidRequest>();
    }
    catch (JsonException)
    {
        return BadRequest("Request body must be a JSON object.");
    }
    catch (InvalidOperationException)
    {
        return BadRequest("Request body must be sent with Content-Type: application/json.");
    }

    if (payload is null)
    {
        return BadRequest("Request body must be a JSON object.");
    }
    if (string.IsNullOrWhiteSpace(payload.Deal))
    {
        return BadRequest("Field 'deal' is required.");
    }
    if (string.IsNullOrWhiteSpace(payload.Vulnerable))
    {
        return BadRequest("Field 'vulnerable' is required.");
    }
    // A non-boolean 'explain' is refused rather than coerced.  Guessing at an opt-in would
    // silently change the response shape for a client that never asked for the expanded object,
    // which is the one thing this capability must not do.
    if (payload.ExplainIsNotBoolean)
    {
        return BadRequest(
            "Field 'explain' must be a boolean. Send \"explain\": true for the expanded " +
            "explanation, or omit it for the default {\"bid\":\"...\"} response.");
    }

    try
    {
        // DEFAULT PATH.  The same library call and the same response record this endpoint has
        // always used, so the body is byte-identical for every client that has not opted in:
        // {"bid":"..."} and nothing else.  Pinned by ExplainCapabilityApiTests.
        if (!payload.ExplainRequested)
        {
            var bid = BridgeBidder.SuggestBid(
                payload.Deal,
                payload.Vulnerable,
                payload.Auction ?? string.Empty,
                SystemOr(payload.BidSystemNS),
                SystemOr(payload.BidSystemEW),
                // Null means "no optional conventions", so a request that predates these fields
                // behaves exactly as it did before.
                payload.ConventionsNS,
                payload.ConventionsEW);

            return Results.Json(new BidResponse(bid));
        }

        // OPTED-IN PATH.  Asks the library for the CallDetails behind the same call, so the
        // explanation is read off the engine's own record of what it chose rather than inferred
        // from the bid string.  SuggestBid is a projection of SuggestCallDetails, so 'bid' here
        // is the identical string the default path would have returned.
        var details = BridgeBidder.SuggestCallDetails(
            payload.Deal,
            payload.Vulnerable,
            payload.Auction ?? string.Empty,
            SystemOr(payload.BidSystemNS),
            SystemOr(payload.BidSystemEW),
            payload.ConventionsNS,
            payload.ConventionsEW);

        // Applicability is per partnership, so only the ACTING seat's own configuration is
        // described.  The other pair's agreements are not this call's business.
        var actingPair = details.PositionState.Direction.Pair();
        var explanation = SuggestBidExplanation.Build(
            details,
            actingPair == Pair.NS ? payload.ConventionsNS : payload.ConventionsEW,
            actingPair == Pair.NS ? SystemOr(payload.BidSystemNS) : SystemOr(payload.BidSystemEW));

        // Call.ToString() is non-null for every Call subclass; the null-forgiving operator keeps
        // the nullable analysis from inventing a warning on a value that cannot be null, and the
        // default path above produces the identical string from the identical expression.
        return Results.Json(new ExplainBidResponse(details.Call.ToString()!, explanation));
    }
    // Known invalid-input/auction errors from the library, per TestBridgeBidder/InvalidArguments.cs:
    // ArgumentException (bidding system, convention identifiers, mutually exclusive conventions,
    // ArgumentNullException), FormatException (deal, vulnerable, call tokens) and AuctionException
    // (illegal sequence). FormatException derives from SystemException, not ArgumentException, so
    // it needs its own clause.
    catch (Exception ex) when (ex is ArgumentException or FormatException or AuctionException)
    {
        return BadRequest(ex.Message);
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Unhandled failure while suggesting a bid.");
        return Results.Json(new ErrorResponse("Internal server error."),
            statusCode: StatusCodes.Status500InternalServerError);
    }
});

app.Run();

static IResult BadRequest(string message) =>
    Results.Json(new ErrorResponse(message), statusCode: StatusCodes.Status400BadRequest);

/// <summary>
/// The one place the library default is substituted for a missing bidding-system field.  Used by
/// BOTH response paths so the default and the expanded answer can never be built from different
/// configurations - which would make 'bid' differ between them.
/// </summary>
static string SystemOr(string? requested) =>
    string.IsNullOrWhiteSpace(requested) ? DefaultBidSystem : requested;

static string? ReadConfiguredUrls(WebApplicationBuilder builder) =>
    FirstNonBlank(builder.Configuration["urls"],
                  Environment.GetEnvironmentVariable("ASPNETCORE_URLS"),
                  Environment.GetEnvironmentVariable("URLS"));

static string? FirstNonBlank(params string?[] values)
{
    foreach (var value in values)
    {
        if (!string.IsNullOrWhiteSpace(value)) return value;
    }
    return null;
}

static int ResolvePort()
{
    // Invalid or out-of-range PORT falls back to the documented default rather than
    // failing to start.
    return int.TryParse(Environment.GetEnvironmentVariable("PORT"), out var port) && port is > 0 and < 65536
        ? port
        : 8080;
}

public partial class Program;
