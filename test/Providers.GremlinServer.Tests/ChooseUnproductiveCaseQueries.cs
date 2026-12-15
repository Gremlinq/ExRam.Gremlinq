using ExRam.Gremlinq.Core;

namespace ExRam.Gremlinq.Providers.GremlinServer.Tests
{
    /// <summary>
    /// The queries of the facts on <c>Unproductive(…)</c> of the choose builder, written once for <see cref="SerializationTests38Base"/>
    /// and <see cref="IntegrationTests38Base"/>. They exist only from TinkerPop 3.8 on: <c>Unproductive(…)</c> throws for a server
    /// below 3.8, which does not know <c>Pick.unproductive</c>, so they cannot be facts of <see cref="Tests.Infrastructure.QueryExecutionTestsBase"/>.
    /// The continuation of <c>Unproductive(…)</c> takes the place of <c>option(unproductive, fail(…))</c>.
    /// </summary>
    internal static class ChooseUnproductiveCaseQueries
    {
        public static IGremlinQuery<string> UnproductiveCase(IGremlinQuerySource g) => g
            .Inject(1, 2, 3)
            .Choose(_ => _
                .On(__ => __.Where(x => x < 3))
                .Case(1, __ => __.Constant("one"))
                .Unproductive(__ => __.Constant("unproductive")));

        public static IGremlinQuery<string> DefaultAndUnproductiveCase(IGremlinQuerySource g) => g
            .Inject(1, 2, 3)
            .Choose(_ => _
                .On(__ => __.Where(x => x < 3))
                .Case(1, __ => __.Constant("one"))
                .Default(__ => __.Constant("other"))
                .Unproductive(__ => __.Constant("unproductive")));

        public static IGremlinQuery<string> OnlyUnproductiveCase(IGremlinQuerySource g) => g
            .Inject(1, 2, 3)
            .Choose(_ => _
                .On(__ => __.Where(x => x < 3))
                .Unproductive(__ => __.Constant("unproductive")));
    }
}
