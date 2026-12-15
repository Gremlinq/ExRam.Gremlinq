namespace ExRam.Gremlinq.Core.Transformation
{
    /// <summary>
    /// Transforms values from one type to another using a chain of <see cref="IConverterFactory"/> instances.
    /// Used for both serialization (query to bytecode) and deserialization (results to .NET types).
    /// </summary>
    public interface ITransformer
    {
        /// <summary>
        /// Attempts to transform the source value to the target type.
        /// </summary>
        /// <typeparam name="TSource">The type of the source value.</typeparam>
        /// <typeparam name="TTarget">The desired target type.</typeparam>
        /// <param name="source">The source value to transform.</param>
        /// <param name="environment">The query environment.</param>
        /// <param name="value">When this method returns <c>true</c>, contains the transformed value. It may be <c>null</c>
        /// when <typeparamref name="TTarget"/> can hold one: a <c>null</c> is a result of its own, not a failure.</param>
        /// <returns><c>true</c> if the transformation succeeded; <c>false</c> if it was declined. A <c>null</c> source is always declined.</returns>
        bool TryTransform<TSource, TTarget>(TSource source, IGremlinQueryEnvironment environment, out TTarget? value);

        /// <summary>
        /// Returns a new transformer with the specified converter factory added to the chain.
        /// </summary>
        /// <param name="converterFactory">The converter factory to add.</param>
        ITransformer Add(IConverterFactory converterFactory);
    }
}
