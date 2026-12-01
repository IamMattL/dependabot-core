using NuGetUpdater.Core.Run;
using NuGetUpdater.Core.Run.ApiModel;

using Xunit;

namespace NuGetUpdater.Core.Test.Run;

public class PullRequestLimitReachedTests
{
    [Fact]
    public async Task PullRequestLimitReachedIsRecordedAsAWarning()
    {
        // arrange
        var endpoints = new List<string>();
        using var http = TestHttpServer.CreateTestStringServer((method, url) =>
        {
            var endpoint = new Uri(url).PathAndQuery["/update_jobs/TEST-ID/".Length..];
            endpoints.Add(endpoint);
            return endpoint == "create_pull_request"
                ? (409, """{"error":"open_pull_request_limit_reached"}""")
                : (204, "");
        });
        var handler = new HttpApiHandler(http.BaseUrl, "TEST-ID");

        // act
        await handler.CreatePullRequest(CreatePullRequest());

        // assert
        Assert.Equal(["create_pull_request", "record_update_job_warning"], endpoints);
    }

    [Theory]
    [InlineData(409, """{"error":"some_other_conflict"}""")]
    [InlineData(409, "not json")]
    [InlineData(400, """{"error":"open_pull_request_limit_reached"}""")]
    public async Task OtherFailuresAreStillReportedAsApiFailures(int statusCode, string responseContent)
    {
        // arrange
        var endpoints = new List<string>();
        using var http = TestHttpServer.CreateTestStringServer((method, url) =>
        {
            endpoints.Add(new Uri(url).PathAndQuery["/update_jobs/TEST-ID/".Length..]);
            return (statusCode, responseContent);
        });
        var handler = new HttpApiHandler(http.BaseUrl, "TEST-ID");

        // act
        var exception = await Assert.ThrowsAsync<HttpApiException>(() => handler.CreatePullRequest(CreatePullRequest()));

        // assert
        Assert.Equal(statusCode, (int)exception.StatusCode!);
        Assert.Equal(["create_pull_request"], endpoints);
    }

    [Fact]
    public void WarningIsSerializedForTheWarningEndpoint()
    {
        var actual = HttpApiHandler.Serialize(new RecordUpdateJobWarning()
        {
            WarnType = "open_pull_request_limit_reached",
            WarnTitle = "Open pull request limit reached",
            WarnDescription = "Maximum number of open pull requests reached",
        });

        Assert.Equal(
            """{"data":{"warn_type":"open_pull_request_limit_reached","warn_title":"Open pull request limit reached","warn_description":"Maximum number of open pull requests reached"}}""",
            actual);
    }

    private static CreatePullRequest CreatePullRequest() => new()
    {
        Dependencies = [],
        UpdatedDependencyFiles = [],
        BaseCommitSha = "base-commit-sha",
        CommitMessage = "commit message",
        PrTitle = "PR title",
        PrBody = "PR body",
        DependencyGroup = null,
    };
}
