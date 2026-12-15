namespace ExRam.Gremlinq.Core
{
    /// <summary>A choose builder with a default branch that allows adding a branch for unproductive traversers or building.</summary>
    /// <typeparam name="TSourceQuery">The source query type.</typeparam>
    /// <typeparam name="TTargetQuery">The result query type.</typeparam>
    public interface IChooseBuilderWithDefault<out TSourceQuery, TTargetQuery> : IChooseBuilderWithCaseOrDefault<TTargetQuery>
        where TSourceQuery : IGremlinQueryBase where TTargetQuery : IGremlinQueryBase
    {
        /// <summary>
        /// Adds a branch that is taken when the choice traversal yields nothing for a traverser.
        /// Corresponds to the Gremlin <c>option(unproductive, ...)</c> modulator on a <c>choose()</c> step, which TinkerPop knows from 3.8 on.
        /// </summary>
        /// <param name="continuation">The traversal to execute for unproductive traversers.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        /// <exception cref="NotSupportedException">The lowest version of <see cref="IGremlinQueryEnvironment.ServerCompatibilityRange"/> is below 3.8.</exception>
        IChooseBuilderWithCaseOrDefault<TTargetQuery> Unproductive(Func<TSourceQuery, TTargetQuery> continuation);
    }
}
