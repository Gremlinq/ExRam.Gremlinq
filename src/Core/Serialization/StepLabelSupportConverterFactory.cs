using System.Runtime.CompilerServices;

using ExRam.Gremlinq.Core.Transformation;
using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core.Serialization
{
    internal sealed class StepLabelSupportConverterFactory : IConverterFactory
    {
        private sealed class DeferConverter<TQuery, TTarget> : IConverter<TQuery, TTarget>
            where TQuery : IGremlinQueryBase
        {
            private readonly IGremlinQueryEnvironment _environment;

            public DeferConverter(IGremlinQueryEnvironment environment)
            {
                _environment = environment;
            }

            bool IConverter<TQuery, TTarget>.TryConvert(TQuery source, ITransformer defer, ITransformer recurse, out TTarget? value)
            {
                ArgumentNullException.ThrowIfNull(defer);
                ArgumentNullException.ThrowIfNull(recurse);

                var stepLabelNames = _stepLabelNames;

                _stepLabelNames = null;

                try
                {
                    return defer.TryTransform(source, _environment, out value);
                }
                finally
                {
                    _stepLabelNames = stepLabelNames;
                }
            }
        }

        private sealed class StepLabelResolutionConverter<TStepLabel, TTarget> : IConverter<TStepLabel, TTarget>
            where TStepLabel : StepLabel
            where TTarget : class
        {
            bool IConverter<TStepLabel, TTarget>.TryConvert(TStepLabel stepLabel, ITransformer defer, ITransformer recurse, out TTarget? value)
            {
                ArgumentNullException.ThrowIfNull(defer);
                ArgumentNullException.ThrowIfNull(recurse);

                if (stepLabel.Identity is string and [not '_', ..] stringIdentity)
                {
                    value = Unsafe.As<TTarget>(stringIdentity);
                    return true;
                }

                var stepLabelNames = _stepLabelNames ??= new Dictionary<StepLabel, Label>();

                if (!stepLabelNames.TryGetValue(stepLabel, out var stepLabelMapping))
                {
                    stepLabelMapping = stepLabelNames.Count;
                    stepLabelNames.Add(stepLabel, stepLabelMapping);
                }

                value = Unsafe.As<TTarget>((string)stepLabelMapping);
                return true;
            }
        }

        [ThreadStatic]
        private static Dictionary<StepLabel, Label>? _stepLabelNames;

        IConverter<TSource, TTarget>? IConverterFactory.TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            if (typeof(IGremlinQueryBase).IsAssignableFrom(typeof(TSource)) && typeof(TTarget) == typeof(Bytecode))
                return Unsafe.As<IConverter<TSource, TTarget>?>(Activator.CreateInstance(typeof(DeferConverter<,>).MakeGenericType(typeof(TSource), typeof(TTarget)), environment));

            if (typeof(StepLabel).IsAssignableFrom(typeof(TSource)) && typeof(TTarget).IsAssignableFrom(typeof(string)))
                return Unsafe.As<IConverter<TSource, TTarget>?>(Activator.CreateInstance(typeof(StepLabelResolutionConverter<,>).MakeGenericType(typeof(TSource), typeof(TTarget))));

            return null;
        }
    }
}

