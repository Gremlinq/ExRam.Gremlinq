using ExRam.Gremlinq.Core.Serialization;
using ExRam.Gremlinq.Tests.Fixtures;
using ExRam.Gremlinq.Tests.Infrastructure;

namespace ExRam.Gremlinq.Core.Tests
{
    public sealed class GroovyGremlinQuerySerializationTests : GroovyGremlinQuerySerializationTestsBase, IClassFixture<GroovyGremlinQuerySerializationFixture>, ISourceFileNameProvider<GroovyGremlinQuerySerializationTests>
    {
        public GroovyGremlinQuerySerializationTests(GroovyGremlinQuerySerializationFixture fixture) : base(
            fixture,
            new SerializingVerifier<GroovyGremlinScript>())
        {
        }

        public static string GetSourceFileName() => SourceFileName.OfThis();
    }
}
