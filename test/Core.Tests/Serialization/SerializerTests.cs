using ExRam.Gremlinq.Core.Transformation;
using FluentAssertions;

using Gremlin.Net.Process.Traversal;

using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Core.Tests
{
    public class SerializerTests
    {
        private sealed class NullConverterFactory<TStaticSource, TStaticTarget> : IConverterFactory
        {
            private sealed class NullConverter<TSource, TTarget> : IConverter<TSource, TTarget>
            {
                public bool TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    value = default;
                    return true;
                }
            }

            public IConverter<TSource, TTarget>? TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment) => typeof(TSource) == typeof(TStaticSource) && typeof(TTarget) == typeof(TStaticTarget)
                ? new NullConverter<TSource, TTarget>()
                : null;
        }

        // Gremlin.Net's P.Within puts its arguments into a List<object>, so a P with a collection that is
        // no IList, or with a plain enumerable, is one built by hand.
        [Fact]
        public void P_with_a_collection_value_serializes_its_items() => SerializedValueOf(new P("within", new Queue<int>([36, 37, 38])))
            .Should()
            .BeEquivalentTo(new object[] { 36, 37, 38 }, options => options.WithStrictOrdering());

        [Fact]
        public void P_with_an_enumerable_value_serializes_its_items() => SerializedValueOf(new P("within", Enumerable.Range(36, 3).Select(x => x)))
            .Should()
            .BeEquivalentTo(new object[] { 36, 37, 38 }, options => options.WithStrictOrdering());

        // Where a byte array is no native type, it serializes as its base64 string. If that string
        // serializes to null, the fallback declines and the byte array is left as it is.
        [Fact]
        public void A_byte_array_whose_base64_string_serializes_to_null_is_not_converted()
        {
            var bytes = new byte[] { 1, 2, 3 };

            SerializedWithNullFor<string, string>(bytes)
                .Should()
                .BeSameAs(bytes);
        }

        // Where a TimeSpan is no native type, it serializes as its milliseconds. If they serialize
        // to null, the fallback declines and the TimeSpan is left as it is.
        [Fact]
        public void A_TimeSpan_whose_milliseconds_serialize_to_null_is_not_converted() => SerializedWithNullFor<double, double?>(TimeSpan.FromSeconds(1))
            .Should()
            .Be(TimeSpan.FromSeconds(1));

        private static object? SerializedWithNullFor<TNullSource, TNullTarget>(object value)
        {
            var environment = g
                .ConfigureEnvironment(static env => env
                    .ConfigureNativeTypes(static nativeTypes => nativeTypes
                        .Remove(typeof(byte[]))
                        .Remove(typeof(TimeSpan)))
                    .ConfigureSerializer(static serializer => serializer
                        .Add(new NullConverterFactory<TNullSource, TNullTarget>())))
                .AsAdmin()
                .Environment;

            return environment.Serializer
                .TransformTo<object>()
                .From(value, environment);
        }

        private static object? SerializedValueOf(P p)
        {
            var environment = g
                .AsAdmin()
                .Environment;

            return environment.Serializer
                .TransformTo<object>()
                .From(p, environment)
                .Should()
                .BeOfType<P>()
                .Subject
                .Value;
        }
    }
}
