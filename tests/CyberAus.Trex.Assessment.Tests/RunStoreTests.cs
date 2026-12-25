using CyberAus.Trex;
using Shouldly;
using Xunit;

namespace CyberAus.Trex.Assessment.Tests;

/// <summary>202-R03 · T11: lifecycle writes, historical reads and failure recovery against the
/// isolated real store.</summary>
public sealed class RunStoreTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("trex-history-").FullName;

    private static AssessmentProgress Run(string id, AssessmentStatus status, int secondsAgo) => new()
    {
        AssessmentId = id,
        OrganisationName = "Example Org",
        Status = status,
        StartedAt = DateTimeOffset.UtcNow.AddSeconds(-secondsAgo),
    };

    [Fact]
    public async Task SaveFindAndListRoundTrip()
    {
        var store = new FileAssessmentRunStore(_root);
        var first = Guid.NewGuid().ToString();
        var second = Guid.NewGuid().ToString();
        await store.SaveAsync(Run(first, AssessmentStatus.Completed, 60));
        await store.SaveAsync(Run(second, AssessmentStatus.Cancelled, 10));

        (await store.FindAsync(first))!.Status.ShouldBe(AssessmentStatus.Completed);
        var list = await store.ListAsync();
        list.Count.ShouldBe(2);
        list[0].AssessmentId.ShouldBe(second, "most recent first");
    }

    [Fact]
    public async Task ReassessmentLeavesEarlierRunsIntact()
    {
        var store = new FileAssessmentRunStore(_root);
        var history = new AssessmentHistoryService(store);
        var first = Guid.NewGuid().ToString();
        await store.SaveAsync(Run(first, AssessmentStatus.Failed, 300));
        var second = Guid.NewGuid().ToString();
        await store.SaveAsync(Run(second, AssessmentStatus.Completed, 10));

        (await history.FindAsync(first))!.Status.ShouldBe(AssessmentStatus.Failed);
        (await history.ListAsync()).Count.ShouldBe(2);
    }

    [Fact]
    public async Task SaveReplacesTheSameRun()
    {
        var store = new FileAssessmentRunStore(_root);
        var id = Guid.NewGuid().ToString();
        await store.SaveAsync(Run(id, AssessmentStatus.InProgress, 5));
        await store.SaveAsync(Run(id, AssessmentStatus.Completed, 5));
        (await store.ListAsync()).Count.ShouldBe(1);
        (await store.FindAsync(id))!.Status.ShouldBe(AssessmentStatus.Completed);
    }

    [Fact]
    public async Task UnknownRunIsNotFoundAndBadIdsAreRejected()
    {
        var store = new FileAssessmentRunStore(_root);
        (await store.FindAsync(Guid.NewGuid().ToString())).ShouldBeNull();
        await Should.ThrowAsync<ArgumentException>(() => store.FindAsync("../outside"));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);
}
