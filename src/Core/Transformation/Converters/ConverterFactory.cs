using System.Runtime.CompilerServices;

namespace ExRam.Gremlinq.Core.Transformation
{
    /// <summary>
    /// Provides factory methods for creating <see cref="IConverterFactory"/> instances from delegate functions.
    /// </summary>
    public static class ConverterFactory
    {
        private sealed class ClassFuncConverterFactory<TStaticSource, TStaticTarget> : IConverterFactory
           where TStaticTarget : class
        {
            private sealed class ClassFuncConverter<TSource, TTarget> : IConverter<TSource, TTarget>
                where TTarget : class
            {
                private readonly IGremlinQueryEnvironment _environment;
                private readonly Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TTarget?> _func;

                public ClassFuncConverter(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func, IGremlinQueryEnvironment environment)
                {
                    _environment = environment;
                    _func = Unsafe.As<Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TTarget?>>(func);
                }

                bool IConverter<TSource, TTarget>.TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    if (source is TStaticSource staticSerialized && _func(staticSerialized, _environment, defer, recurse) is { } requested)
                    {
                        value = requested;

                        return true;
                    }

                    value = null;
                    return false;
                }
            }

            private readonly Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> _func;

            public ClassFuncConverterFactory(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func)
            {
                _func = func;
            }

            IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                return (typeof(TSource).IsAssignableFrom(typeof(TStaticSource)) || typeof(TStaticSource).IsAssignableFrom(typeof(TSource))) && typeof(TTarget).IsAssignableFrom(typeof(TStaticTarget))
                    ? (IConverter<TSource, TTarget>?)Activator.CreateInstance(typeof(ClassFuncConverter<,>).MakeGenericType(typeof(TStaticSource), typeof(TStaticTarget), typeof(TSource), typeof(TTarget)), _func, environment)
                    : null;
            }
        }

        private sealed class StructFuncConverterFactory<TStaticSource, TStaticTarget> : IConverterFactory
            where TStaticTarget : struct
        {
            private sealed class StructToClassFuncConverter<TSource, TTarget> : IConverter<TSource, TTarget>
                where TTarget : class
            {
                private readonly IGremlinQueryEnvironment _environment;
                private readonly Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TTarget?> _func;

                public StructToClassFuncConverter(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func, IGremlinQueryEnvironment environment)
                {
                    _environment = environment;
                    _func = (source, env, defer, recurse) => (TTarget?)(object?)func(source, env, defer, recurse);
                }

                bool IConverter<TSource, TTarget>.TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    if (source is TStaticSource staticSource && _func(staticSource, _environment, defer, recurse) is { } requested)
                    {
                        value = requested;

                        return true;
                    }

                    value = null;
                    return false;
                }
            }

            private sealed class StructToStructFuncConverter<TSource> : IConverter<TSource, TStaticTarget>
            {
                private readonly IGremlinQueryEnvironment _environment;
                private readonly Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> _func;

                public StructToStructFuncConverter(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func, IGremlinQueryEnvironment environment)
                {
                    _func = func;
                    _environment = environment;
                }

                bool IConverter<TSource, TStaticTarget>.TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TStaticTarget value)
                {
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    if (source is TStaticSource staticSource && _func(staticSource, _environment, defer, recurse) is { } requested)
                    {
                        value = requested;

                        return true;
                    }

                    value = default;

                    return false;
                }
            }

            private readonly Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> _func;

            public StructFuncConverterFactory(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func)
            {
                _func = func;
            }

            IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                if ((typeof(TSource).IsAssignableFrom(typeof(TStaticSource)) || typeof(TStaticSource).IsAssignableFrom(typeof(TSource))) && typeof(TTarget).IsAssignableFrom(typeof(TStaticTarget)))
                {
                    if (typeof(TTarget).IsClass)
                        return Unsafe.As<IConverter<TSource, TTarget>?>(Activator.CreateInstance(typeof(StructToClassFuncConverter<,>).MakeGenericType(typeof(TStaticSource), typeof(TStaticTarget), typeof(TSource), typeof(TTarget)), _func, environment));

                    if (typeof(TStaticTarget) == typeof(TTarget))
                        return Unsafe.As<IConverter<TSource, TTarget>>(new StructToStructFuncConverter<TSource>(_func, environment));

                    throw new NotSupportedException($"Unable to create an instance of {nameof(IConverter<,>)} for {typeof(TSource).FullName} and {typeof(TTarget).FullName}.");
                }

                return null;
            }
        }

        private sealed class ChainConverterFactory<TStaticSource, TIntermediateSource, TStaticTarget> : IConverterFactory
        {
            private sealed class ChainConverter<TSource, TTarget> : IConverter<TSource, TTarget>
            {
                private readonly IGremlinQueryEnvironment _environment;

                public ChainConverter(IGremlinQueryEnvironment environment)
                {
                    _environment = environment;
                }

                bool IConverter<TSource, TTarget>.TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value)
                {
                    ArgumentNullException.ThrowIfNull(defer);
                    ArgumentNullException.ThrowIfNull(recurse);

                    value = default;

                    if (recurse.TryTransform(source, _environment, out TIntermediateSource? intermediate))
                    {
                        if (recurse.TryTransform(intermediate, _environment, out value))
                        {
                            return true;
                        }
                    }

                    return false;
                }
            }

            IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                return typeof(TStaticSource).IsAssignableFrom(typeof(TSource)) && typeof(TTarget).IsAssignableFrom(typeof(TStaticTarget))
                    ? (IConverter<TSource, TTarget>?)Activator.CreateInstance(typeof(ChainConverter<,>).MakeGenericType(typeof(TStaticSource), typeof(TIntermediateSource), typeof(TStaticTarget), typeof(TSource), typeof(TTarget)), environment)
                    : null;
            }
        }

        /// <summary>
        /// Creates a converter factory from a function that converts from <typeparamref name="TStaticSource"/> to a struct type <typeparamref name="TStaticTarget"/>.
        /// A <c>null</c> returned by <paramref name="func"/> declines the conversion, so that the next converter is asked; a converter
        /// made here can therefore never answer <c>null</c>. To answer <c>null</c>, implement <see cref="IConverter{TSource, TTarget}"/> directly.
        /// </summary>
        /// <typeparam name="TStaticSource">The source type.</typeparam>
        /// <typeparam name="TStaticTarget">The target value type.</typeparam>
        /// <param name="func">The conversion function. Receives the source value, environment, defer transformer, and recurse transformer.</param>
        public static IConverterFactory Create<TStaticSource, TStaticTarget>(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func)
            where TStaticTarget : struct
        {
            ArgumentNullException.ThrowIfNull(func);

            return new StructFuncConverterFactory<TStaticSource, TStaticTarget>(func);
        }

        /// <summary>
        /// Creates a converter factory from a function that converts from <typeparamref name="TStaticSource"/> to a reference type <typeparamref name="TStaticTarget"/>.
        /// A <c>null</c> returned by <paramref name="func"/> declines the conversion, so that the next converter is asked; a converter
        /// made here can therefore never answer <c>null</c>. To answer <c>null</c>, implement <see cref="IConverter{TSource, TTarget}"/> directly.
        /// </summary>
        /// <typeparam name="TStaticSource">The source type.</typeparam>
        /// <typeparam name="TStaticTarget">The target reference type.</typeparam>
        /// <param name="func">The conversion function. Receives the source value, environment, defer transformer, and recurse transformer.</param>
        public static IConverterFactory Create<TStaticSource, TStaticTarget>(Func<TStaticSource, IGremlinQueryEnvironment, ITransformer, ITransformer, TStaticTarget?> func)
            where TStaticTarget : class
        {
            ArgumentNullException.ThrowIfNull(func);

            return new ClassFuncConverterFactory<TStaticSource, TStaticTarget>(func);
        }

        internal static IConverterFactory Chain<TStaticSource, TIntermediateSource, TStaticTarget>() => new ChainConverterFactory<TStaticSource, TIntermediateSource, TStaticTarget>();
    }
}
