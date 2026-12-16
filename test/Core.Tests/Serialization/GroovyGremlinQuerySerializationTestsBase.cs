using ExRam.Gremlinq.Tests.Infrastructure;

namespace ExRam.Gremlinq.Core.Tests
{
    /// <summary>
    /// The facts of <see cref="QueryExecutionTestsBase"/> written as a Groovy script, answering like
    /// <see cref="GroovyGremlinQuerySerializationTests"/>, the leaf that owns the snapshots. A class for another server compatibility
    /// range derives from here and overrides the facts written differently there.
    /// </summary>
    public abstract class GroovyGremlinQuerySerializationTestsBase : QueryExecutionTestsBase
    {
        protected GroovyGremlinQuerySerializationTestsBase(GremlinqFixture fixture, GremlinQueryVerifier verifier) : base(fixture, verifier.WithSnapshotsOf<GroovyGremlinQuerySerializationTests>())
        {
        }

        [Fact]
        public virtual SettingsTask Variable_wrap() => _g
            .V()
            .Properties()
            .Properties(Enumerable
                .Range(1, 1000)
                .Select(x => x.ToString())
                .ToArray())
            .Verify();
    }
}
