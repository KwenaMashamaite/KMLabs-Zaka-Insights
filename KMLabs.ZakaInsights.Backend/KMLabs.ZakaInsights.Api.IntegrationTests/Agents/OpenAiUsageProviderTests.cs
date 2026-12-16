using System.Net;
using System.Text;
using KMLabs.ZakaInsights.Agents.Clients;
using KMLabs.ZakaInsights.Agents.Options;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Agents;

[TestFixture]
public sealed class OpenAiUsageProviderTests
{
    private static readonly DateOnly Start = new(2026, 12, 1);
    private static readonly DateOnly End = new(2026, 12, 2);

    [Test]
    public async Task ProjectScopedUsageNeverIncludesAnotherProjectOrAggregate()
    {
        using var handler = new StubHandler(request =>
        {
            Assert.That(request.RequestUri!.Host, Is.EqualTo("api.openai.com"));
            Assert.That(Uri.UnescapeDataString(request.RequestUri.Query), Does.Contain("project_ids[]=proj_Allowed")
                .And.Contain("group_by[]=project_id"));
            return request.RequestUri.AbsolutePath.EndsWith("/costs", StringComparison.Ordinal)
                ? Response("""
                    {"has_more":false,"data":[{"results":[{"project_id":"proj_Allowed","amount":{"value":2.5,"currency":"usd"}},
                      {"project_id":"proj_Other","amount":{"value":900,"currency":"usd"}},
                      {"project_id":null,"amount":{"value":999,"currency":"usd"}}]}]}
                    """)
                : Response("""
                    {"data":[{"results":[{"project_id":"proj_Allowed","model":"gpt-6.2-sol","input_tokens":100,"output_tokens":20,"num_model_requests":1},
                      {"project_id":"proj_Other","model":"gpt-6.2-sol","input_tokens":999,"output_tokens":999,"num_model_requests":6}]}]}
                    """);
        });
        using var http = new HttpClient(handler);
        var report = await Provider(http, "proj_Allowed").GetAsync(Start, End, true, CancellationToken.None);

        Assert.Multiple(() =>
        {
            Assert.That(report.ProjectId, Is.EqualTo("proj_Allowed"));
            Assert.That(report.Status, Is.EqualTo("available"));
            Assert.That(report.ReportedCost, Is.EqualTo(2.5m));
            Assert.That(report.Currency, Is.EqualTo("USD"));
            Assert.That(report.Models.Single().InputTokens, Is.EqualTo(100));
        });
    }

    [Test]
    public async Task MissingExplicitProjectDoesNotCallOrganizationEndpoint()
    {
        using var handler = new StubHandler(_ => throw new InvalidOperationException("No outbound call allowed."));
        using var http = new HttpClient(handler);
        var report = await Provider(http, null).GetAsync(Start, End, true, CancellationToken.None);

        Assert.That(report.Status, Is.EqualTo("not_configured"));
        Assert.That(report.ReportedCost, Is.Null);
        Assert.That(handler.Calls, Is.Zero);
    }

    [Test]
    public async Task IncompletePaginationAndUnavailableUsageDoNotLookLikeZeroSpend()
    {
        using var handler = new StubHandler(request => request.RequestUri!.AbsolutePath.EndsWith("/costs", StringComparison.Ordinal)
            ? Response("""
                {"has_more":true,"next_page":"repeated","data":[{"results":[{"project_id":"proj_Allowed","amount":{"value":2.5,"currency":"usd"}}]}]}
                """)
            : new HttpResponseMessage(HttpStatusCode.Forbidden));
        using var http = new HttpClient(handler);
        var report = await Provider(http, "proj_Allowed").GetAsync(Start, End, true, CancellationToken.None);

        Assert.That(report.Status, Is.EqualTo("unavailable"));
        Assert.That(report.Models, Is.Empty);
        Assert.That(report.ReportedCost, Is.Null);
    }

    private static OpenAiUsageProvider Provider(HttpClient client, string? project) =>
        new(client, Microsoft.Extensions.Options.Options.Create(new OpenAiUsageOptions { ProjectId = project, AdminApiKey = "synthetic-test-only" }),
            NullLogger<OpenAiUsageProvider>.Instance);

    private static HttpResponseMessage Response(string json) =>
        new(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            return Task.FromResult(respond(request));
        }
    }
}
