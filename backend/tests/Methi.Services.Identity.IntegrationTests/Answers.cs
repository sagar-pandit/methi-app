using System.Text.Json.Nodes;

namespace Methi.Services.Identity.IntegrationTests;

/// <summary>Compares what two requesters can see.</summary>
public static class Answers
{
    // Different for every request, whatever the address.
    private static readonly string[] AlwaysDifferent = ["attemptId", "traceId"];

    public static async Task AssertAlikeAsync(HttpResponseMessage one, HttpResponseMessage other)
    {
        Assert.Equal(one.StatusCode, other.StatusCode);
        Assert.Equal(Headers(one), Headers(other));
        Assert.Equal(await BodyAsync(one), await BodyAsync(other));
    }

    private static IEnumerable<string> Headers(HttpResponseMessage response) =>
        response.Headers.Concat(response.Content.Headers)
            .Select(header => $"{header.Key}: {string.Join(',', header.Value)}").Order();

    private static async Task<string> BodyAsync(HttpResponseMessage response)
    {
        var body = JsonNode.Parse(await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken))!;
        foreach (var name in AlwaysDifferent.Where(name => body[name] is not null))
        {
            body[name] = "different";
        }

        return body.ToJsonString();
    }
}
