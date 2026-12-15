namespace ExRam.Gremlinq.Core
{
    /// <summary>A choose builder with a condition traversal set, ready for case branches.</summary>
    /// <typeparam name="TSourceQuery">The source query type.</typeparam>
    /// <typeparam name="TElement">The type of the element used for case matching.</typeparam>
    public interface IChooseBuilderWithCondition<out TSourceQuery, in TElement>
        where TSourceQuery : IGremlinQueryBase
    {
        /// <summary>
        /// Adds a case branch that is taken when the choice traversal produces a value equal to <paramref name="element"/>.
        /// Corresponds to the Gremlin <c>option()</c> modulator on a <c>choose()</c> step.
        /// </summary>
        /// <typeparam name="TTargetQuery">The query type produced by the branch.</typeparam>
        /// <param name="element">The value to match.</param>
        /// <param name="continuation">The traversal to execute for this case.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        IChooseBuilderWithCase<TSourceQuery, TElement, TTargetQuery> Case<TTargetQuery>(TElement element, Func<TSourceQuery, TTargetQuery> continuation) where TTargetQuery : IGremlinQueryBase;

        /// <summary>
        /// Adds a default branch that is taken when no case matches.
        /// Corresponds to the Gremlin <c>option(none, ...)</c> modulator on a <c>choose()</c> step.
        /// </summary>
        /// <typeparam name="TTargetQuery">The query type produced by the default branch.</typeparam>
        /// <param name="continuation">The traversal to execute as default.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        IChooseBuilderWithDefault<TSourceQuery, TTargetQuery> Default<TTargetQuery>(Func<TSourceQuery, TTargetQuery> continuation) where TTargetQuery : IGremlinQueryBase;

        /// <summary>
        /// Adds a branch that is taken when the choice traversal yields nothing for a traverser.
        /// Corresponds to the Gremlin <c>option(unproductive, ...)</c> modulator on a <c>choose()</c> step, which TinkerPop knows from 3.8 on.
        /// </summary>
        /// <typeparam name="TTargetQuery">The query type produced by the branch for unproductive traversers.</typeparam>
        /// <param name="continuation">The traversal to execute for unproductive traversers.</param>
        /// <seealso href="https://tinkerpop.apache.org/docs/current/reference/#choose-step">Reference Documentation - Choose Step</seealso>
        /// <exception cref="NotSupportedException">The lowest version of <see cref="IGremlinQueryEnvironment.ServerCompatibilityRange"/> is below 3.8.</exception>
        IChooseBuilderWithCaseOrDefault<TTargetQuery> Unproductive<TTargetQuery>(Func<TSourceQuery, TTargetQuery> continuation) where TTargetQuery : IGremlinQueryBase;
    }
}
