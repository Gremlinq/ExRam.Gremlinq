using System.Dynamic;

using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Core.GraphElements;
using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Transformation;
using ExRam.Gremlinq.Tests.Entities;

using FluentAssertions;

using Newtonsoft.Json.Linq;

namespace ExRam.Gremlinq.Support.NewtonsoftJson.Tests
{
    // A JSON null never reaches the places below with a null of its own (a JSON null is answered
    // before), so a converter of the user's that answers null stands in for it here. The members of a
    // property that cannot be read are reached from JSON.
    public class NullResultTests
    {
        private sealed class NullAnsweringConverterFactory<TNullSource, TNullTarget> : IConverterFactory
            where TNullTarget : class
        {
            private sealed class NullAnsweringConverter : IConverter<TNullSource, TNullTarget>
            {
                public bool TryConvert(TNullSource source, ITransformer defer, ITransformer recurse, out TNullTarget? value)
                {
                    value = null;

                    return true;
                }
            }

            public IConverter<TSource, TTarget>? TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment) => typeof(TSource) == typeof(TNullSource) && typeof(TTarget) == typeof(TNullTarget)
                ? (IConverter<TSource, TTarget>)(object)new NullAnsweringConverter()
                : null;
        }

        [Fact]
        public void Property_whose_value_is_read_as_null_is_declined()
        {
            var environment = Environment(new NullAnsweringConverterFactory<JValue, string>());

            environment.Deserializer
                .TransformTo<Property<string>>()
                .TryFrom(new JValue("x"), environment, out _)
                .Should()
                .BeFalse();
        }

        [Fact]
        public void Property_whose_value_cannot_be_read_is_declined()
        {
            var environment = Environment();

            environment.Deserializer
                .TransformTo<Property<int>>()
                .TryFrom(new JValue("abc"), environment, out _)
                .Should()
                .BeFalse();
        }

        // DynamicObjectConverterFactory declines; what answers then is not decided here
        // (ExRam.Gremlinq#2495), only that it is no dynamic object over a null.
        [Fact]
        public void Dynamic_object_whose_entries_are_read_as_null_is_declined()
        {
            var environment = Environment(new NullAnsweringConverterFactory<JObject, IDictionary<string, object?>>());

            environment.Deserializer
                .TransformTo<object>()
                .From(JObject.Parse("""{ "a": 1 }"""), environment)
                .Should()
                .NotBeAssignableTo<DynamicObject>();
        }

        [Fact]
        public void Property_whose_key_cannot_be_read_has_no_key()
        {
            var environment = Environment();

            environment.Deserializer
                .TransformTo<Property<string>>()
                .From(JObject.Parse("""{ "key": { "a": 1 }, "value": "x" }"""), environment)
                .Should()
                .BeEquivalentTo(new { Key = (string?)null, Value = "x" });
        }

        [Fact]
        public void VertexProperty_whose_label_cannot_be_read_has_no_label()
        {
            var environment = Environment();

            environment.Deserializer
                .TransformTo<VertexProperty<string>>()
                .From(JObject.Parse("""{ "id": 1, "label": { "a": 1 }, "value": "x" }"""), environment)
                .Should()
                .BeEquivalentTo(new { Label = (string?)null, Value = "x" });
        }

        private static IGremlinQueryEnvironment Environment(IConverterFactory? converterFactory = null) => GremlinQueryEnvironment.Invalid
            .UseModel(GraphModel.FromBaseTypes<Vertex, Edge>())
            .UseNewtonsoftJson()
            .ConfigureDeserializer(deserializer => converterFactory is { } factory
                ? deserializer.Add(factory)
                : deserializer);
    }
}
