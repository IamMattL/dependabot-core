namespace NuGetUpdater.Core.Run.ApiModel;

public sealed record RecordUpdateJobWarning
{
    public required string WarnType { get; init; }
    public required string WarnTitle { get; init; }
    public required string WarnDescription { get; init; }
}
