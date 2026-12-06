// ---- Fixture: namespace gia lap "module" de thu luat. Khong nam trong assembly san pham nen khong bi quet. ----
using StudyFlow.Application.Modules.FixtureBeta;
using StudyFlow.Application.Modules.FixtureBeta.Ports;

namespace StudyFlow.Application.Modules.FixtureAlpha
{
    public sealed class ReachesIntoBetaInternals
    {
        public object Use() => new BetaInternal();
    }

    public sealed class UsesBetaPort
    {
        public IBetaPort? Port { get; set; }

        public string? Call() => Port?.Name;
    }

    public sealed class UsesOwnHelper
    {
        public object Use() => new AlphaHelper();
    }

    public sealed class HidesViolationInGenericAndLambda
    {
        public List<BetaInternal> Items { get; } = [];

        public Func<object> Factory => () => new BetaInternal();
    }

    public sealed class AlphaHelper;
}

namespace StudyFlow.Application.Modules.FixtureBeta
{
    public sealed class BetaInternal;
}

namespace StudyFlow.Application.Modules.FixtureBeta.Ports
{
    public interface IBetaPort
    {
        string Name { get; }
    }
}
