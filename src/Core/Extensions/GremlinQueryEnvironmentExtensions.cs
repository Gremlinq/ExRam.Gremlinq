using System.Collections.Immutable;

using ExRam.Gremlinq.Core.Steps;

using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core
{
    /// <summary>Extension methods for <see cref="IGremlinQueryEnvironment"/>.</summary>
    public static class GremlinQueryEnvironmentExtensions
    {
        /// <summary>
        /// Determines whether the environment supports the given type, either natively or via a known conversion.
        /// </summary>
        /// <param name="environment">The query environment.</param>
        /// <param name="type">The type to check.</param>
        public static bool SupportsType(this IGremlinQueryEnvironment environment, Type type)
        {
            ArgumentNullException.ThrowIfNull(environment);
            ArgumentNullException.ThrowIfNull(type);

            if (environment.SupportsTypeNatively(type))
                return true;

            if (type == typeof(byte[]))
                return environment.SupportsTypeNatively(typeof(string));

            if (type == typeof(TimeSpan))
                return environment.SupportsTypeNatively(typeof(double));

            return false;
        }

        /// <summary>
        /// Determines whether the environment natively supports the given type.
        /// </summary>
        /// <param name="environment">The query environment.</param>
        /// <param name="type">The type to check.</param>
        public static bool SupportsTypeNatively(this IGremlinQueryEnvironment environment, Type type)
        {
            ArgumentNullException.ThrowIfNull(environment);
            ArgumentNullException.ThrowIfNull(type);

            return environment is ICachingGremlinQueryEnvironment cachingEnvironment
                ? cachingEnvironment.FrozenNativeTypes.Contains(type)
                : environment.NativeTypes.Contains(type);
        }

        // The step that filters out all traversers on the server: none() as long as the lowest version of the range
        // is below 3.8.0, discard() once it is not.
        internal static Step GetDiscardStep(this IGremlinQueryEnvironment environment) => environment.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0)
            ? DiscardStep.Instance
            : NoneStep.Instance;

        // The step that filters by a traversal on the value of a key: has(key, traversal) as long as the lowest version of
        // the range is below 3.8.0, otherwise the filter a 3.7 server executes for it, where() with the traversal behind the step that takes the
        // value of the key. 3.8 removed has(key, traversal). A 3.8 server still accepts it, but the traversal never matches.
        internal static Step GetHasTraversalStep(this IGremlinQueryEnvironment environment, Key key, Traversal traversal)
        {
            if (!environment.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0))
                return new HasTraversalStep(key, traversal);

            Step valueStep = key.RawKey switch
            {
                T t when T.Id.Equals(t) => IdStep.Instance,
                T t when T.Label.Equals(t) => LabelStep.Instance,
                T t => new ValuesStep(ImmutableArray.Create(t.EnumValue)),
                var name => new ValuesStep(ImmutableArray.Create((string)name))
            };

            return new WhereTraversalStep(Traversal.Empty
                .Push(valueStep)
                .Push(traversal.Steps));
        }

        // The step that aggregates into a side-effect: aggregate(scope, x) as long as the lowest version of the range is
        // below 3.8.0. 3.8 removed aggregate(local, x), so from then on the local scope becomes local(aggregate(x)).
        internal static Step GetAggregateStep(this IGremlinQueryEnvironment environment, Scope scope, StepLabel stepLabel) => Scope.Local.Equals(scope) && environment.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0)
            ? new LocalStep(Traversal.Empty.Push(new AggregateStep(Scope.Global, stepLabel)))
            : new AggregateStep(scope, stepLabel);

        // Whether limit(local, 1), tail(local, 1) and range(local, n, n + 1) go to the server as map(unfold().limit(1).fold())
        // and its like, so that they keep their single result in a list: where the option asks for it, as long as the lowest
        // version of the range is below 3.8.0. From 3.8 on, these steps return a list themselves.
        internal static bool WorksAroundRangeInconsistencies(this IGremlinQueryEnvironment environment) => environment.Options.GetValue(GremlinqOption.WorkaroundRangeInconsistencies) && !environment.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0);
    }
}
