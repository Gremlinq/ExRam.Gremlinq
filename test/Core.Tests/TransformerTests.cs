using ExRam.Gremlinq.Core.Transformation;
using FluentAssertions;
using static ExRam.Gremlinq.Core.Transformation.ConverterFactory;

namespace ExRam.Gremlinq.Core.Tests
{
    public class TransformerTests
    {
        // Answers every request for a string with a successful null, which no converter made by
        // ConverterFactory.Create can do: there a null declines.
        private sealed class NullStringConverterFactory : IConverterFactory
        {
            private sealed class NullConverter<TSource, TTarget> : IConverter<TSource, TTarget>
            {
                public bool TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    value = default;
                    return true;
                }
            }

            public IConverter<TSource, TTarget>? TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment) => typeof(TTarget) == typeof(string)
                ? new NullConverter<TSource, TTarget>()
                : null;
        }

        [Fact]
        public async Task Empty() => await Verify(TryFrom<string>(Transformer.Empty,
           "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Base_type() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<object, string>((_, _, _, _) => "overridden")),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Base_type_in_request() => await Verify(TryFrom<object>(Transformer.Empty
            .Add(Create<object, string>((_, _, _, _) => "overridden")),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Base_type_in_request_with_struct_available() => await Verify(TryFrom<object>(Transformer.Empty
           .Add(Create<object, int>((_, _, _, _) => 36)),
           "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Override1() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((_, _, _, _) => "overridden 1")),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Override2() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((_, _, _, _) => "overridden 1"))
            .Add(Create<string, string>((_, _, _, _) => "overridden 2")),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Recurse() => await Verify(TryFrom<int>(Transformer.Empty
            .Add(Create<string, int>((_, env, _, recurse) => TryFrom<int>(recurse, 36, env))),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public void Recurse_wrong_type() => Transformer.Empty
            .Add(Create<string, int>((_, env, _, recurse) => TryFrom<int>(recurse, 36, env)))
            .TryTransform<int, string>(36, GremlinQueryEnvironment.Invalid, out var _)
            .Should()
            .BeFalse();

        [Fact]
        public async Task Recurse_to_previous_override() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<int, string>((serialized, _, _, _) => serialized.ToString()))
            .Add(Create<string, string>((serialized, env, _, recurse) => TryFrom<string>(recurse, serialized.Length, env))),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Recurse_to_later_override() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((serialized, env, _, recurse) => TryFrom<string>(recurse, serialized.Length, env)))
            .Add(Create<int, string>((serialized, _, _, _) => serialized.ToString())),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Defer() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((_, _, _, _) => "overridden 1"))
            .Add(Create<string, string>((serialized, env, defer, _) => "overridden 2" + " " + defer.TransformTo<string>().From(serialized, env))),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Defer_3() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((_, _, _, _) => "3"))
            .Add(Create<string, string>((serialized, env, defer, _) => "2 " + defer.TransformTo<string>().From(serialized, env)))
            .Add(Create<string, string>((serialized, env, defer, _) => "1 " + defer.TransformTo<string>().From(serialized, env))),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Defer_3_with_recurse() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((serialized, env, _, recurse) => serialized switch
            {
                "deferred twice" => recurse.TransformTo<string>().From("recursed", env),
                _ => throw new InvalidOperationException()
            }))
            .Add(Create<string, string>((serialized, env, defer, _) => serialized switch
            {
                "deferred once" => defer.TransformTo<string>().From("deferred twice", env),
                _ => throw new InvalidOperationException()
            }))
            .Add(Create<string, string>((serialized, env, defer, _) => serialized switch
            {
                "serialized" => defer.TransformTo<string>().From("deferred once", env),
                "recursed" => "success",
                _ => throw new InvalidOperationException()
            })),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Defer_with_recurse() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<string, string>((serialized, env, _, recurse) => serialized switch
            {
                "deferred" => recurse.TransformTo<string>().From("recursed", env),
                _ => throw new InvalidOperationException()
            }))
            .Add(Create<string, string>((serialized, env, defer, _) => serialized switch
            {
                "serialized" => defer.TransformTo<string>().From("deferred", env),
                "recursed" => "success",
                _ => throw new InvalidOperationException()
            })),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public async Task Defer_with_recurse_different_types() => await Verify(TryFrom<string>(Transformer.Empty
            .Add(Create<int, string>((serialized, env, _, recurse) => serialized switch
            {
                42 => recurse.TransformTo<string>().From(DateTime.Now, env),
                _ => throw new InvalidOperationException()
            }))
            .Add(Create<string, string>((serialized, env, defer, _) => serialized switch
            {
                "serialized" => defer.TransformTo<string>().From(42, env),
                "recursed" => "success",
                _ => throw new InvalidOperationException()
            }))
            .Add(Create<DateTime, string>((_, _, _, _) => "success")),
            "serialized", GremlinQueryEnvironment.Invalid));

        [Fact]
        public void Struct_converter_returning_null_does_not_transform() => Transformer.Empty
            .Add(Create<string, int>((_, _, _, _) => null))
            .TryTransform<string, int>("serialized", GremlinQueryEnvironment.Invalid, out _)
            .Should()
            .BeFalse();

        [Fact]
        public void Struct_converter_returning_null_does_not_transform_to_ValueType() => Transformer.Empty
            .Add(Create<string, int>((_, _, _, _) => null))
            .TryTransform<string, ValueType>("serialized", GremlinQueryEnvironment.Invalid, out _)
            .Should()
            .BeFalse();

        [Fact]
        public void Converter_answering_null_ends_the_chain()
        {
            var earlierConverterAsked = false;

            Transformer.Empty
                .Add(Create<string, string>((_, _, _, _) =>
                {
                    earlierConverterAsked = true;
                    return "earlier";
                }))
                .Add(new NullStringConverterFactory())
                .TryTransform<string, string>("serialized", GremlinQueryEnvironment.Invalid, out var value)
                .Should()
                .BeTrue();

            value
                .Should()
                .BeNull();

            earlierConverterAsked
                .Should()
                .BeFalse();
        }

        [Fact]
        public void TryFrom_answers_a_null_result_as_a_success()
        {
            Transformer.Empty
                .Add(new NullStringConverterFactory())
                .TransformTo<string>()
                .TryFrom("serialized", GremlinQueryEnvironment.Invalid, out var value)
                .Should()
                .BeTrue();

            value
                .Should()
                .BeNull();
        }

        [Fact]
        public void TryFrom_answers_a_decline_as_a_failure() => Transformer.Empty
            .TransformTo<string>()
            .TryFrom(36, GremlinQueryEnvironment.Invalid, out _)
            .Should()
            .BeFalse();

        [Fact]
        public void From_returns_a_null_result() => Transformer.Empty
            .Add(new NullStringConverterFactory())
            .TransformTo<string>()
            .From("serialized", GremlinQueryEnvironment.Invalid)
            .Should()
            .BeNull();

        [Fact]
        public void From_throws_on_a_decline() => Transformer.Empty
            .Invoking(transformer => transformer
                .TransformTo<string>()
                .From(36, GremlinQueryEnvironment.Invalid))
            .Should()
            .Throw<InvalidCastException>();

        // A null source is declined, and the exception names the type it was asked for from, since a
        // null has no type of its own.
        [Fact]
        public void From_throws_on_a_null_source() => Transformer.Empty
            .Invoking(transformer => transformer
                .TransformTo<string>()
                .From<Uri?>(null, GremlinQueryEnvironment.Invalid))
            .Should()
            .Throw<InvalidCastException>()
            .WithMessage($"Cannot convert {typeof(Uri)} to {typeof(string)}.");

        [Fact]
        public void ConverterKey_equals_an_object_with_the_same_parts()
        {
            var environment = GremlinQueryEnvironment.Invalid;
            var key = new Transformer.ConverterKey(environment, typeof(string), typeof(string), typeof(object));

            key.Equals((object)new Transformer.ConverterKey(environment, typeof(string), typeof(string), typeof(object))).Should().BeTrue();
            key.Equals((object)new Transformer.ConverterKey(environment.ConfigureOptions(options => options), typeof(string), typeof(string), typeof(object))).Should().BeFalse();
            key.Equals("key").Should().BeFalse();
        }

        // TransformTo<T>().TryFrom with null for a decline, as the snapshots of these tests were
        // recorded with.
        private static TTarget? TryFrom<TTarget>(ITransformer transformer, object? source, IGremlinQueryEnvironment environment)
            where TTarget : class => transformer.TransformTo<TTarget>().TryFrom(source, environment, out var value)
                ? value
                : null;

        private static TTarget? TryFrom<TTarget>(ITransformer transformer, object? source, IGremlinQueryEnvironment environment, TTarget? _ = null)
            where TTarget : struct => transformer.TransformTo<TTarget>().TryFrom(source, environment, out var value)
                ? value
                : null;
    }
}
