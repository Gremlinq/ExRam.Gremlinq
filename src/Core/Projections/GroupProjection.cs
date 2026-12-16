using ExRam.Gremlinq.Core.Steps;
using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core.Projections
{
    /// <summary>Represents a projection for grouped key-value results.</summary>
    public sealed class GroupProjection : Projection
    {
        private readonly int _hashCode;
        private readonly Projection _keyProjection;
        private readonly Projection _valueProjection;

        internal GroupProjection(Projection keyProjection, Projection valueProjection)
        {
            _keyProjection = keyProjection;
            _valueProjection = valueProjection;
            _hashCode = HashCode.Combine(typeof(GroupProjection), keyProjection, valueProjection);
        }

        /// <summary>Determines whether <paramref name="obj"/> is a group projection with equal key and value projections.</summary>
        /// <param name="obj">The object to compare with.</param>
        public override bool Equals(object? obj) => obj is GroupProjection other && _keyProjection.Equals(other._keyProjection) && _valueProjection.Equals(other._valueProjection);

        /// <inheritdoc />
        public override int GetHashCode() => _hashCode;

        /// <inheritdoc />
        public override Traversal ToTraversal(IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            var keyProjectionTraversal = _keyProjection.ToTraversal(environment);
            var valueProjectionTraversal = _valueProjection.ToTraversal(environment);

            return (keyProjectionTraversal.Count == 0 && valueProjectionTraversal.Count == 0)
                ? Traversal.Empty
                : new MapStep(Traversal
                    .Create(
                        4,
                        (keyProjectionTraversal, valueProjectionTraversal),
                        static (steps, state) =>
                        {
                            var (keyProjectionTraversal, valueProjectionTraversal) = state;

                            steps[0] = UnfoldStep.Instance;
                            steps[1] = GroupStep.Instance;

                            steps[2] = new GroupStep.ByTraversalStep(Traversal
                                .Create(
                                    keyProjectionTraversal.Count + 1,
                                    keyProjectionTraversal,
                                    static (steps, keyProjectionTraversal) =>
                                    {
                                        steps[0] = new SelectColumnStep(Column.Keys);

                                        keyProjectionTraversal.Steps
                                            .CopyTo(steps[1..]);
                                    }));

                            steps[3] = new GroupStep.ByTraversalStep(Traversal
                                .Create(
                                    valueProjectionTraversal.Count + 1,
                                    valueProjectionTraversal,
                                    static (steps, valueProjectionTraversal) =>
                                    {
                                        steps[0] = new SelectColumnStep(Column.Values);

                                        valueProjectionTraversal.Steps
                                            .CopyTo(steps[1..]);
                                    }));
                        }));
        }

        /// <inheritdoc />
        public override Projection Lower() => Empty;
    }
}
