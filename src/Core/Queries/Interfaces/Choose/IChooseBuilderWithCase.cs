namespace ExRam.Gremlinq.Core
{
    /// <summary>A choose builder that has at least one case and allows adding more cases or a default.</summary>
    /// <typeparam name="TSourceQuery">The source query type.</typeparam>
    /// <typeparam name="TElement">The type of the element used for case matching.</typeparam>
    /// <typeparam name="TTargetQuery">The result query type.</typeparam>
    public interface IChooseBuilderWithCase<out TSourceQuery, in TElement, TTargetQuery> : IChooseBuilderWithCaseOrDefault<TTargetQuery>
        where TSourceQuery : IGremlinQueryBase where TTargetQuery : IGremlinQueryBase
    {
        /// <summary>
        /// Adds a case branch that is taken when the choice traversal produces a value equal to <paramref name="element"/>.
        /// Corresponds to the Gremlin <c>option()</c> modulator on a <c>choose()</c> step.
        /// </summary>
        /// <param name="element">The value to match.</param>
        /// <param name="continuation">The traversal to execute for this case.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        IChooseBuilderWithCase<TSourceQuery, TElement, TTargetQuery> Case(TElement element, Func<TSourceQuery, TTargetQuery> continuation);

        /// <summary>
        /// Adds a default branch that is taken when no case matches.
        /// Corresponds to the Gremlin <c>option(none, ...)</c> modulator on a <c>choose()</c> step.
        /// </summary>
        /// <param name="continuation">The traversal to execute as default.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        IChooseBuilderWithDefault<TSourceQuery, TTargetQuery> Default(Func<TSourceQuery, TTargetQuery> continuation);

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
