using System.Collections.Concurrent;
using System.Reflection;

namespace ExRam.Gremlinq.Core.Transformation
{
    internal static class TransformerExtensions
    {
        // TransformTo<T>().TryFrom for a target type known only at runtime: false for a decline,
        // true with a possibly null value for a result.
        public readonly struct TransformToBuilderForType
        {
            private delegate bool TryFromDelegate<in TSource>(ITransformer transformer, TSource source, IGremlinQueryEnvironment environment, out object? value);

            private readonly Type _type;
            private readonly ITransformer _deserializer;

            private static readonly ConcurrentDictionary<(Type, Type), Delegate> TryFromDelegates = new();

            public TransformToBuilderForType(ITransformer deserializer, Type type)
            {
                if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(Nullable<>))
                    type = type.GetGenericArguments()[0];

                _type = type;
                _deserializer = deserializer;
            }

            public bool TryFrom<TSource>(TSource source, IGremlinQueryEnvironment environment, out object? value) => ((TryFromDelegate<TSource>)GetDelegate(typeof(TSource), _type))(_deserializer, source, environment, out value);

            // A method of its own rather than a lambda: the dictionary already keeps one delegate per
            // pair of types, so the compiler's cache for a static lambda would only ever be filled.
            private static Delegate GetDelegate(Type sourceType, Type targetType) => TryFromDelegates
                .GetOrAdd(
                    (sourceType, targetType),
                    static tuple =>
                    {
                        var (sourceType, targetType) = tuple;

                        return typeof(TransformToBuilderForType)
                            .GetMethod(nameof(TryFromCore), BindingFlags.Static | BindingFlags.NonPublic)!
                            .MakeGenericMethod(sourceType, targetType)
                            .CreateDelegate(typeof(TryFromDelegate<>).MakeGenericType(sourceType));
                    });

            private static bool TryFromCore<TSource, TTarget>(ITransformer deserializer, TSource source, IGremlinQueryEnvironment environment, out object? value)
            {
                if (deserializer.TryTransform<TSource, TTarget>(source, environment, out var target))
                {
                    value = target;
                    return true;
                }

                value = null;
                return false;
            }
        }

        public static TransformToBuilderForType TransformTo(this ITransformer deserializer, Type type) => new(deserializer, type);
    }
}
