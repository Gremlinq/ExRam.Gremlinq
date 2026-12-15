using ExRam.Gremlinq.Core.Deserialization;

using FluentAssertions;

namespace ExRam.Gremlinq.Core.Tests
{
    public class DeserializerTests
    {
        [Fact]
        public async Task Empty() => Deserializer.Default
            .Invoking(deserializer => deserializer
                .TransformTo<string>().TryFrom(42, GremlinQueryEnvironment.Invalid, out _))
            .Should()
            .Throw<InvalidOperationException>();
    }
}
