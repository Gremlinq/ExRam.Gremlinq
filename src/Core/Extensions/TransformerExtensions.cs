using ExRam.Gremlinq.Core.Transformation;

namespace ExRam.Gremlinq.Core
{
    /// <summary>
    /// Extension methods for <see cref="ITransformer"/> that transform to a target type, either throwing when the transformation
    /// is declined (<see cref="TransformToBuilder{TTarget}.From{TSource}"/>) or telling a decline from a result (<see cref="TransformToBuilder{TTarget}.TryFrom{TSource}"/>).
    /// </summary>
    public static class TransformerExtensions
    {
        /// <summary>
        /// A builder that transforms a source to a target type.
        /// </summary>
        /// <typeparam name="TTarget">The target type.</typeparam>
        public readonly struct TransformToBuilder<TTarget>
        {
            private readonly ITransformer _transformer;

            /// <summary>
            /// Initializes a new instance of <see cref="TransformToBuilder{TTarget}"/>.
            /// </summary>
            /// <param name="transformer">The transformer to use.</param>
            public TransformToBuilder(ITransformer transformer)
            {
                ArgumentNullException.ThrowIfNull(transformer);

                _transformer = transformer;
            }

            /// <summary>
            /// Transforms the given source value. Throws <see cref="InvalidCastException"/> when the transformation is declined.
            /// Returns <c>null</c> when <c>null</c> is the result of the transformation, which it can be when <typeparamref name="TTarget"/>
            /// can hold one. Use <see cref="TryFrom{TSource}"/> to tell a decline from a <c>null</c> result without an exception.
            /// </summary>
            /// <typeparam name="TSource">The source type.</typeparam>
            /// <param name="source">The source value.</param>
            /// <param name="environment">The query environment.</param>
            public TTarget From<TSource>(TSource source, IGremlinQueryEnvironment environment)
            {
                ArgumentNullException.ThrowIfNull(environment);

                return TryFrom(source, environment, out var value)
                    ? value!
                    : throw new InvalidCastException($"Cannot convert {source?.GetType() ?? typeof(TSource)} to {typeof(TTarget)}.");
            }

            /// <summary>
            /// Attempts to transform the given source value.
            /// </summary>
            /// <typeparam name="TSource">The source type.</typeparam>
            /// <param name="source">The source value.</param>
            /// <param name="environment">The query environment.</param>
            /// <param name="value">When this method returns <c>true</c>, contains the transformed value, which may be <c>null</c>
            /// when <typeparamref name="TTarget"/> can hold one.</param>
            /// <returns><c>true</c> if the transformation succeeded, with a possibly <c>null</c> result; <c>false</c> if it was declined.</returns>
            public bool TryFrom<TSource>(TSource source, IGremlinQueryEnvironment environment, out TTarget? value)
            {
                ArgumentNullException.ThrowIfNull(environment);

                return _transformer.TryTransform(source, environment, out value);
            }
        }

        /// <summary>
        /// Creates a <see cref="TransformToBuilder{TTarget}"/> for transformations to <typeparamref name="TTarget"/>.
        /// </summary>
        /// <typeparam name="TTarget">The target type.</typeparam>
        /// <param name="transformer">The transformer to use.</param>
        public static TransformToBuilder<TTarget> TransformTo<TTarget>(this ITransformer transformer)
        {
            ArgumentNullException.ThrowIfNull(transformer);

            return new(transformer);
        }
    }
}
