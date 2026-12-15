using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Core.Transformation;

using Newtonsoft.Json.Linq;

namespace ExRam.Gremlinq.Support.NewtonsoftJson
{
    // Answers a JSON null with null wherever the requested type can hold one: a reference type or
    // a Nullable<T>. A type that cannot hold one gets no converter here, and the null is declined
    // by everything else. A token type is left out: whether a token can be a result is not decided
    // here (ExRam.Gremlinq#2495). Registered last, this converter is asked before every other
    // built-in one, so no converter that unwraps or reads a token ever sees a null of its own.
    internal sealed class NullConverterFactory : IConverterFactory
    {
        private sealed class NullConverter<TSource, TTarget> : IConverter<TSource, TTarget>
            where TSource : JValue
        {
            public bool TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
            {
                ArgumentNullException.ThrowIfNull(source);
                ArgumentNullException.ThrowIfNull(defer);
                ArgumentNullException.ThrowIfNull(recurse);

                value = default;

                return source.Type == JTokenType.Null;
            }
        }

        IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            return typeof(JValue).IsAssignableFrom(typeof(TSource)) && (!typeof(TTarget).IsValueType || Nullable.GetUnderlyingType(typeof(TTarget)) is not null) && !typeof(JToken).IsAssignableFrom(typeof(TTarget))
                ? (IConverter<TSource, TTarget>?)Activator.CreateInstance(typeof(NullConverter<,>).MakeGenericType(typeof(TSource), typeof(TTarget)))
                : null;
        }
    }
}
