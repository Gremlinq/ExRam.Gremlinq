namespace ExRam.Gremlinq.Core.Transformation
{
    /// <summary>
    /// Converts values of type <typeparamref name="TSource"/> to <typeparamref name="TTarget"/>.
    /// </summary>
    /// <typeparam name="TSource">The source type.</typeparam>
    /// <typeparam name="TTarget">The target type.</typeparam>
    public interface IConverter<in TSource, TTarget>
    {
        /// <summary>
        /// Attempts to convert the source value to the target type.
        /// </summary>
        /// <param name="source">The source value.</param>
        /// <param name="defer">A transformer that delegates to the previous converters in the chain.</param>
        /// <param name="recurse">A transformer that delegates to all converters in the chain.</param>
        /// <param name="value">When this method returns <c>true</c>, contains the converted value. It may be <c>null</c>
        /// when <typeparamref name="TTarget"/> can hold one: a <c>null</c> is a result of its own and ends the chain like any other.</param>
        /// <returns><c>true</c> if the conversion succeeded; <c>false</c> to decline, so that the next converter is asked.</returns>
        bool TryConvert(TSource source, ITransformer defer, ITransformer recurse, out TTarget? value);
    }
}
