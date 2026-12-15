using Newtonsoft.Json.Linq;
using ExRam.Gremlinq.Core.GraphElements;
using ExRam.Gremlinq.Core.Transformation;
using ExRam.Gremlinq.Core;
using System.Linq.Expressions;
using System.Reflection;

namespace ExRam.Gremlinq.Support.NewtonsoftJson
{
    // Reads a property the caller asks for from a scalar, which is its value. A property never holds
    // a null, so a scalar whose value is read as null is declined before a constructor is called. A
    // JSON null asked for as a property never gets here: it is a null, not a property of one.
    internal sealed class ScalarToPropertyConverterFactory : IConverterFactory
    {
        private sealed class ScalarToPropertyConverter<TTargetProperty, TTargetPropertyValue> : IConverter<JValue, TTargetProperty>
            where TTargetProperty : Property
        {
            private readonly IGremlinQueryEnvironment _environment;
            private readonly Func<TTargetPropertyValue, TTargetProperty?> _constructor;

            public ScalarToPropertyConverter(IGremlinQueryEnvironment environment, ConstructorInfo constructor)
            {
                var lambdaParam = Expression.Parameter(typeof(TTargetPropertyValue));

                _environment = environment;
                _constructor = Expression
                    .Lambda<Func<TTargetPropertyValue, TTargetProperty?>>(Expression.New(constructor, lambdaParam), lambdaParam)
                    .Compile();
            }

            bool IConverter<JValue, TTargetProperty>.TryConvert(JValue serialized, ITransformer defer, ITransformer recurse, out TTargetProperty? value)
            {
                ArgumentNullException.ThrowIfNull(serialized);
                ArgumentNullException.ThrowIfNull(defer);
                ArgumentNullException.ThrowIfNull(recurse);

                if (recurse.TryTransform<JValue, TTargetPropertyValue>(serialized, _environment, out var maybePropertyValue) && maybePropertyValue is { } propertyValue)
                {
                    if (_constructor(propertyValue) is { } requestedProperty)
                    {
                        value = requestedProperty;
                        return true;
                    }
                }

                value = null;
                return false;
            }
        }

        IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            if (typeof(TSource) == typeof(JValue) && typeof(TTarget).TryGetGenericArgumentsOf(typeof(Property<>)) is [var targetPropertyValueType])
            {
                if (typeof(TTarget).GetConstructor([targetPropertyValueType]) is { } constructor)
                    return (IConverter<TSource, TTarget>?)Activator.CreateInstance(typeof(ScalarToPropertyConverter<,>).MakeGenericType(typeof(TTarget), targetPropertyValueType), environment, constructor);
            }

            return null;
        }
    }
}
