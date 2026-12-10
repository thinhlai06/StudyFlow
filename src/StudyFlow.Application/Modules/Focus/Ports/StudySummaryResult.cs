namespace StudyFlow.Application.Modules.Focus.Ports;

public sealed record StudySummaryResult(
    StudyGroupBy GroupBy,
    IReadOnlyList<StudyMinutes> Items,
    int TotalMinutes);
