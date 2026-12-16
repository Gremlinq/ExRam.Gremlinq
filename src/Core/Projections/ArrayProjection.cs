using ExRam.Gremlinq.Core.Steps;

namespace ExRam.Gremlinq.Core.Projections
{
    /// <summary>Represents a projection for array/folded results.</summary>
    public sealed class ArrayProjection : Projection
    {
        private readonly int _hashCode;
        private readonly Projection _inner;

        internal ArrayProjection(Projection inner)
        {
            _inner = inner;
            _hashCode = HashCode.Combine(typeof(ArrayProjection), inner);
        }

        /// <summary>Determines whether <paramref name="obj"/> is an array projection of an equal inner projection.</summary>
        /// <param name="obj">The object to compare with.</param>
        public override bool Equals(object? obj) => obj is ArrayProjection other && _inner.Equals(other._inner);

        /// <inheritdoc />
        public override int GetHashCode() => _hashCode;

        /// <inheritdoc />
        public override Traversal ToTraversal(IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            var inner = _inner.ToTraversal(environment);

            if (inner.Count > 0)
            {
                return new MapStep(Traversal.Create(
                    inner.Count + 2,
                    inner,
                    static (steps, inner) =>
                    {
                        steps[0] = UnfoldStep.Instance;
                        steps[^1] = FoldStep.Instance;

                        inner
                            .Steps
                            .CopyTo(steps[1..]);
                    }));
            }

            return Traversal.Empty;
        }

        /// <summary>Returns the inner projection by removing the array wrapping.</summary>
        public Projection Unfold() => _inner;

        /// <inheritdoc />
        public override Projection Lower() => Empty;
    }
}
