using Mono.Cecil;
using StudyFlow.Application.Modules.Cards;
using StudyFlow.Application.Modules.Focus.Ports;

namespace StudyFlow.Architecture.Tests.Modules.Focus
{
    public sealed class StudyLogPortConsumerTests
    {
        [Fact]
        public void Ac11_CardsCanUseStudyLogPortAndItsContractTypes()
        {
            var consumer = typeof(StudyLogPortConsumer);
            using var assembly = AssemblyDefinition.ReadAssembly(consumer.Assembly.Location);
            var definition = assembly.MainModule.GetType(consumer.FullName!);

            Assert.Empty(ModuleBoundaryRule.FindViolations(definition));
        }
    }
}

namespace StudyFlow.Application.Modules.Cards
{
    internal sealed class StudyLogPortConsumer(IStudyLogService service)
    {
        public Task<RecordStudyLogResult> RecordAsync(DateTime endedAtUtc, CancellationToken ct) =>
            service.RecordAsync(new RecordStudyLogRequest(StudyLogKind.Review, 10, endedAtUtc, "review-test"), ct);

        public Task<IReadOnlyDictionary<DateOnly, int>> GetMinutesAsync(DateOnly day, CancellationToken ct) =>
            service.GetMinutesByDayAsync(day, day, ct);

        public Task<StudySummaryResult> SummarizeAsync(DateOnly day, CancellationToken ct) =>
            service.GetSummaryAsync(day, day, StudyGroupBy.Day, ct);
    }
}
