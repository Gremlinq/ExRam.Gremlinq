// ReSharper disable ArrangeThisQualifier
using ExRam.Gremlinq.Core.Projections;
using ExRam.Gremlinq.Core.Steps;

using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core
{
    internal partial class GremlinQuery<T1, T2, T3, T4>
    {
        private sealed class ChooseBuilder<TTargetQuery, TPickElement> :
            IChooseBuilder<GremlinQuery<T1, T2, T3, T4>>,
            IChooseBuilderWithCondition<GremlinQuery<T1, T2, T3, T4>, TPickElement>,
            IChooseBuilderWithCase<GremlinQuery<T1, T2, T3, T4>, TPickElement, TTargetQuery>,
            IChooseBuilderWithDefault<GremlinQuery<T1, T2, T3, T4>, TTargetQuery>
                where TTargetQuery : IGremlinQueryBase
        {
            private static readonly FailStep UnproductiveChoiceFailStep = new("The choice traversal of choose() yielded nothing");

            private readonly Projection _projection;
            private readonly FastImmutableList<Step> _steps;
            private readonly GremlinQuery<T1, T2, T3, T4> _query;
            private readonly Traversal? _defaultTraversal;
            private readonly Traversal? _unproductiveTraversal;

            public ChooseBuilder(GremlinQuery<T1, T2, T3, T4> query) : this(query, FastImmutableList<Step>.Empty, query.Steps.Projection, null, null)
            {

            }

            private ChooseBuilder(GremlinQuery<T1, T2, T3, T4> query, FastImmutableList<Step> steps, Projection projection, Traversal? defaultTraversal, Traversal? unproductiveTraversal)
            {
                _steps = steps;
                _query = query;
                _projection = projection;
                _defaultTraversal = defaultTraversal;
                _unproductiveTraversal = unproductiveTraversal;
            }

            public IChooseBuilderWithCondition<GremlinQuery<T1, T2, T3, T4>, TNewPickElement> On<TNewPickElement>(Func<GremlinQuery<T1, T2, T3, T4>, IGremlinQueryBase<TNewPickElement>> chooseContinuation)
            {
                var traversal = _query
                    .Continue()
                    .With(chooseContinuation)
                    .Build(static (_, traversal) => traversal);

                return new ChooseBuilder<TTargetQuery, TNewPickElement>(
                    _query,
                    _steps
                        .Push(new ChooseOptionTraversalStep(traversal)),
                    _projection
                        .Lowest(traversal),
                    _defaultTraversal,
                    _unproductiveTraversal);
            }
             
            public IChooseBuilderWithCase<GremlinQuery<T1, T2, T3, T4>, TPickElement, TNewTargetQuery> Case<TNewTargetQuery>(TPickElement element, Func<GremlinQuery<T1, T2, T3, T4>, TNewTargetQuery> continuation) where TNewTargetQuery : IGremlinQueryBase
            {
                var traversal = _query
                    .Continue()
                    .With(continuation)
                    .Build(static (_, traversal) => traversal);

                return new ChooseBuilder<TNewTargetQuery, TPickElement>(
                    _query,
                    _steps
                        .Push(new OptionTraversalStep(element, traversal)),
                    _projection
                        .Lowest(traversal),
                    _defaultTraversal,
                    _unproductiveTraversal);
            }

            public IChooseBuilderWithDefault<GremlinQuery<T1, T2, T3, T4>, TNewTargetQuery> Default<TNewTargetQuery>(Func<GremlinQuery<T1, T2, T3, T4>, TNewTargetQuery> continuation) where TNewTargetQuery : IGremlinQueryBase
            {
                var traversal = _query
                    .Continue()
                    .With(continuation)
                    .Build(static (_, traversal) => traversal);

                return new ChooseBuilder<TNewTargetQuery, TPickElement>(
                    _query,
                    _steps,
                    _projection
                        .Lowest(traversal),
                    traversal,
                    _unproductiveTraversal);
            }

            public IChooseBuilderWithCase<GremlinQuery<T1, T2, T3, T4>, TPickElement, TTargetQuery> Case(TPickElement element, Func<GremlinQuery<T1, T2, T3, T4>, TTargetQuery> continuation) => Case<TTargetQuery>(element, continuation);

            public IChooseBuilderWithCaseOrDefault<TNewTargetQuery> Unproductive<TNewTargetQuery>(Func<GremlinQuery<T1, T2, T3, T4>, TNewTargetQuery> continuation) where TNewTargetQuery : IGremlinQueryBase
            {
                var range = _query.Environment.ServerCompatibilityRange;

                if (!range.LowestIsAtLeast(TinkerPopVersions.V3_8_0))
                    throw new NotSupportedException($"Unproductive(…) needs a server of TinkerPop 3.8 or higher, which knows Pick.unproductive. The lowest version of the server compatibility range ({range.Lowest} to {range.Highest}) is below 3.8. Configure a range from 3.8 on with ConfigureServerCompatibilityRange(…).");

                var traversal = _query
                    .Continue()
                    .With(continuation)
                    .Build(static (_, traversal) => traversal);

                return new ChooseBuilder<TNewTargetQuery, TPickElement>(
                    _query,
                    _steps,
                    _projection
                        .Lowest(traversal),
                    _defaultTraversal,
                    traversal);
            }

            public IChooseBuilderWithDefault<GremlinQuery<T1, T2, T3, T4>, TTargetQuery> Default(Func<GremlinQuery<T1, T2, T3, T4>, TTargetQuery> continuation) => Default<TTargetQuery>(continuation);

            public IChooseBuilderWithCaseOrDefault<TTargetQuery> Unproductive(Func<GremlinQuery<T1, T2, T3, T4>, TTargetQuery> continuation) => Unproductive<TTargetQuery>(continuation);

            // 3.8's choose() passes unmatched and unproductive traversers through, where 3.7 filters the unmatched ones
            // and fails on the unproductive ones ("Automatic Pass-through for Unproductive and Unmatched Predicates" and
            // "Pick.unproductive for Unproductive Predicates" in https://tinkerpop.apache.org/docs/3.8.0/upgrade/#choose-semantics).
            // From 3.8 on, option(none, discard()) without a default case filters the unmatched ones and
            // option(unproductive, fail(…)) fails on the unproductive ones, so the query keeps the type of its cases and
            // the semantics of 3.7. A default case takes the place of discard(), a case of its own for unproductive
            // traversers (Unproductive(…), from 3.8 on only) the place of fail(…). Neither is part of the steps: both
            // are kept in fields and added after the cases.
            public TTargetQuery Build() => _query
                .Continue()
                .Build(
                    static (builder, tuple) =>
                    {
                        var steps = tuple._steps;
                        var environment = builder.OuterQuery.Environment;

                        if (environment.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0))
                        {
                            steps = steps
                                .Push(new OptionTraversalStep(null, tuple._defaultTraversal ?? Traversal.Empty.Discard(environment)))
                                .Push(new OptionTraversalStep(Pick.Unproductive, tuple._unproductiveTraversal ?? Traversal.Empty.Push(UnproductiveChoiceFailStep)));
                        }
                        else if (tuple._defaultTraversal is { } defaultTraversal)
                            steps = steps.Push(new OptionTraversalStep(null, defaultTraversal));

                        return builder
                            .AddSteps(steps.AsSpan())
                            .WithNewProjection(tuple._projection)
                            .BuildAs<TTargetQuery>();
                    },
                    (_steps, _projection, _defaultTraversal, _unproductiveTraversal));
        }
    }
}
