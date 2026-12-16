using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Projections;
using ExRam.Gremlinq.Tests.Entities;
using FluentAssertions;
using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Core.Tests
{
    public class ProjectionEqualityTests
    {
        private readonly IGremlinQuerySource _g;

        public ProjectionEqualityTests()
        {
            _g = g
                .ConfigureEnvironment(x => x.UseModel(GraphModel
                    .FromBaseTypes<Vertex, Edge>()));
        }

        [Fact]
        public void Tuple_projections_with_the_same_keys_and_projections_are_equal()
        {
            var projection = TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()));
            var other = TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()));

            projection
                .Should()
                .BeOfType<TupleProjection>()
                .And
                .NotBeSameAs(other);

            projection
                .Should()
                .Be(other);

            projection
                .GetHashCode()
                .Should()
                .Be(other.GetHashCode());
        }

        [Fact]
        public void Tuple_projections_with_the_same_entries_in_another_order_are_not_equal() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Should()
            .NotBe(TupleOf(("id", static __ => __.Id()), ("out", static __ => __.Out())));

        [Fact]
        public void Tuple_projections_with_another_key_are_not_equal() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Should()
            .NotBe(TupleOf(("in", static __ => __.Out()), ("id", static __ => __.Id())));

        [Fact]
        public void Tuple_projections_with_another_inner_projection_are_not_equal() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Should()
            .NotBe(TupleOf(("out", static __ => __.OutE()), ("id", static __ => __.Id())));

        [Fact]
        public void Tuple_projections_with_another_number_of_entries_are_not_equal() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Should()
            .NotBe(TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()), ("in", static __ => __.In())));

        [Fact]
        public void Array_projections_of_equal_inner_projections_are_equal()
        {
            var projection = ProjectionOf(_g.V().Fold());
            var other = ProjectionOf(_g.V().Fold());

            projection
                .Should()
                .BeOfType<ArrayProjection>()
                .And
                .NotBeSameAs(other);

            projection
                .Should()
                .Be(other);

            projection
                .GetHashCode()
                .Should()
                .Be(other.GetHashCode());
        }

        [Fact]
        public void Array_projections_of_different_inner_projections_are_not_equal() => ProjectionOf(_g.V().Fold())
            .Should()
            .NotBe(ProjectionOf(_g.E().Fold()));

        [Fact]
        public void Group_projections_with_equal_key_and_value_projections_are_equal()
        {
            var projection = GroupOf(static __ => __.Out(), static __ => __.OutE().Fold());
            var other = GroupOf(static __ => __.Out(), static __ => __.OutE().Fold());

            projection
                .Should()
                .BeOfType<GroupProjection>()
                .And
                .NotBeSameAs(other);

            projection
                .Should()
                .Be(other);

            projection
                .GetHashCode()
                .Should()
                .Be(other.GetHashCode());
        }

        [Fact]
        public void Group_projections_with_another_key_projection_are_not_equal() => GroupOf(static __ => __.Out(), static __ => __.OutE().Fold())
            .Should()
            .NotBe(GroupOf(static __ => __.OutE(), static __ => __.OutE().Fold()));

        [Fact]
        public void Group_projections_with_another_value_projection_are_not_equal() => GroupOf(static __ => __.Out(), static __ => __.OutE().Fold())
            .Should()
            .NotBe(GroupOf(static __ => __.Out(), static __ => __.Out().Fold()));

        [Fact]
        public void Nested_tuple_projections_built_apart_are_equal()
        {
            var projection = NestedTuple();
            var other = NestedTuple();

            projection
                .Should()
                .NotBeSameAs(other);

            projection
                .Should()
                .Be(other);

            projection
                .GetHashCode()
                .Should()
                .Be(other.GetHashCode());
        }

        [Fact]
        public void A_tuple_projection_is_not_equal_to_an_array_projection() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Should()
            .NotBe(ProjectionOf(_g.V().Fold()));

        [Fact]
        public void A_tuple_projection_is_not_equal_to_a_singleton_projection() => TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
            .Equals(Projection.Vertex)
            .Should()
            .BeFalse();

        [Fact]
        public void An_array_projection_is_not_equal_to_a_singleton_projection() => ProjectionOf(_g.V().Fold())
            .Equals(Projection.Vertex)
            .Should()
            .BeFalse();

        [Fact]
        public void A_group_projection_is_not_equal_to_a_tuple_projection() => GroupOf(static __ => __.Out(), static __ => __.OutE().Fold())
            .Should()
            .NotBe(TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id())));

        [Fact]
        public void No_projection_is_equal_to_null()
        {
            TupleOf(("out", static __ => __.Out()), ("id", static __ => __.Id()))
                .Equals(null)
                .Should()
                .BeFalse();

            ProjectionOf(_g.V().Fold())
                .Equals(null)
                .Should()
                .BeFalse();

            GroupOf(static __ => __.Out(), static __ => __.OutE().Fold())
                .Equals(null)
                .Should()
                .BeFalse();
        }

        private Projection TupleOf(params (string Key, Func<IVertexGremlinQuery<Vertex>, IGremlinQueryBase> Projection)[] entries)
        {
            var query = _g
                .V<Vertex>()
                .Project(_ =>
                {
                    var builder = _.ToDynamic();

                    foreach (var (key, projection) in entries)
                    {
                        builder = builder.By(key, projection);
                    }

                    return builder;
                });

            return ProjectionOf(query);
        }

        private Projection GroupOf<TKey, TValue>(Func<IVertexGremlinQuery<Vertex>, IGremlinQueryBase<TKey>> keyProjection, Func<IVertexGremlinQuery<Vertex>, IGremlinQueryBase<TValue>> valueProjection) => ProjectionOf(_g
            .V<Vertex>()
            .Group(_ => _
                .ByKey(keyProjection)
                .ByValue(valueProjection)));

        private Projection NestedTuple() => ProjectionOf(_g
            .V<Vertex>()
            .Project(_ => _
                .ToDynamic()
                .By("inner", __ => __
                    .Project(___ => ___
                        .ToDynamic()
                        .By("out", ____ => ____.Out())
                        .By("id", ____ => ____.Id())))
                .By("folded", __ => __
                    .Out()
                    .Fold())));

        private static Projection ProjectionOf(IGremlinQueryBase query) => query
            .ToTraversal()
            .Projection;
    }
}
