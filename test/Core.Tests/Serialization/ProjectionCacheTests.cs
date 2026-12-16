using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Serialization;
using ExRam.Gremlinq.Core.Transformation;
using ExRam.Gremlinq.Tests.Entities;
using FluentAssertions;
using FluentAssertions.Equivalency;
using Gremlin.Net.Process.Traversal;
using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Core.Tests
{
    public class ProjectionCacheTests
    {
        private sealed class NoConverterFactory : IConverterFactory
        {
            public IConverter<TSource, TTarget>? TryCreate<TSource, TTarget>(IGremlinQueryEnvironment environment) => null;
        }

        private readonly IGremlinQuerySource _g;

        public ProjectionCacheTests()
        {
            _g = CreateQuerySource();
        }

        [Fact]
        public void Equal_projections_built_apart_serialize_to_the_same_instructions()
        {
            var bytecode = Serialize(_g.V<RichVertex>().Project(TupleOfOutAndId));
            var other = Serialize(_g.V<RichVertex>().Project(TupleOfOutAndId));

            other
                .Should()
                .BeEquivalentTo(bytecode, Strictly);

            other.StepInstructions[^1]
                .Should()
                .BeSameAs(bytecode.StepInstructions[^1]);
        }

        [Fact]
        public void A_cached_vertex_projection_serializes_as_on_a_fresh_environment() => ShouldSerializeAsOnAFreshEnvironment(static g => g
            .V<RichVertex>());

        [Fact]
        public void A_cached_array_projection_serializes_as_on_a_fresh_environment() => ShouldSerializeAsOnAFreshEnvironment(static g => g
            .V<RichVertex>()
            .Fold());

        [Fact]
        public void A_cached_group_projection_serializes_as_on_a_fresh_environment() => ShouldSerializeAsOnAFreshEnvironment(static g => g
            .V<RichVertex>()
            .Group(_ => _
                .ByKey(__ => __.Label())
                .ByValue(__ => __.Out().Fold())));

        [Fact]
        public void A_cached_tuple_projection_nested_three_levels_serializes_as_on_a_fresh_environment() => ShouldSerializeAsOnAFreshEnvironment(static g => g
            .V<RichVertex>()
            .Project(_ => _
                .ToDynamic()
                .By("first", __ => __
                    .Project(___ => ___
                        .ToDynamic()
                        .By("second", ____ => ____
                            .Project(_____ => _____
                                .ToDynamic()
                                .By("third", ______ => ______.Out())
                                .By("id", ______ => ______.Id())))
                        .By("edges", ____ => ____.OutE().Fold())))
                .By("vertex", __ => __.In())));

        [Fact]
        public void An_environment_with_empty_projection_value_protection_does_not_use_the_cache_of_the_environment_it_was_derived_from()
        {
            var unprotected = Serialize(_g.V<RichVertex>().Project(TupleOfOutAndId));

            var protectedBytecode = Serialize(_g
                .ConfigureEnvironment(static env => env
                    .ConfigureOptions(static options => options.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
                .V<RichVertex>()
                .Project(TupleOfOutAndId));

            protectedBytecode
                .Should()
                .BeEquivalentTo(
                    Serialize(CreateQuerySource()
                        .ConfigureEnvironment(static env => env
                            .ConfigureOptions(static options => options.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
                        .V<RichVertex>()
                        .Project(TupleOfOutAndId)),
                    Strictly)
                .And
                .NotBeEquivalentTo(unprotected, Strictly);
        }

        [Fact]
        public void An_environment_without_meta_properties_does_not_use_the_cache_of_the_environment_it_was_derived_from()
        {
            var withMetaProperties = Serialize(_g.V<RichVertex>());

            var withoutMetaProperties = Serialize(_g
                .ConfigureEnvironment(static env => env
                    .ConfigureFeatureSet(static featureSet => featureSet.ConfigureVertexFeatures(static features => features & ~VertexFeatures.MetaProperties)))
                .V<RichVertex>());

            withoutMetaProperties
                .Should()
                .BeEquivalentTo(
                    Serialize(CreateQuerySource()
                        .ConfigureEnvironment(static env => env
                            .ConfigureFeatureSet(static featureSet => featureSet.ConfigureVertexFeatures(static features => features & ~VertexFeatures.MetaProperties)))
                        .V<RichVertex>()),
                    Strictly)
                .And
                .NotBeEquivalentTo(withMetaProperties, Strictly);
        }

        [Fact]
        public void Another_serializer_than_the_one_of_the_environment_neither_fills_nor_uses_its_cache()
        {
            var g = _g
                .ConfigureEnvironment(static env => env
                    .ConfigureSerializer(static serializer => serializer.Add(new NoConverterFactory())));

            var environment = g
                .AsAdmin()
                .Environment;

            var beforeCached = SerializeWith(Serializer.Default, g.V<RichVertex>());
            var cached = SerializeWith(environment.Serializer, g.V<RichVertex>());
            var afterCached = SerializeWith(Serializer.Default, g.V<RichVertex>());

            afterCached
                .Should()
                .BeEquivalentTo(cached, Strictly);

            beforeCached.StepInstructions[^1]
                .Should()
                .NotBeSameAs(cached.StepInstructions[^1]);

            afterCached.StepInstructions[^1]
                .Should()
                .NotBeSameAs(cached.StepInstructions[^1]);

            SerializeWith(environment.Serializer, g.V<RichVertex>()).StepInstructions[^1]
                .Should()
                .BeSameAs(cached.StepInstructions[^1]);
        }

        [Fact]
        public void A_query_without_projection_serializes_as_before()
        {
            var expected = new Bytecode();

            expected.AddStep("V");
            expected.AddStep("hasLabel", nameof(RichVertex));
            expected.AddStep("count");

            Serialize(_g.V<RichVertex>().Count())
                .Should()
                .BeEquivalentTo(expected, Strictly);
        }

        [Fact]
        public void Step_labels_of_a_query_with_a_projection_keep_their_names()
        {
            var first = Serialize(StepLabelQuery());
            var second = Serialize(StepLabelQuery());

            AsLabelsOf(first)
                .Should()
                .Equal("_a", "_b");

            AsLabelsOf(second)
                .Should()
                .Equal("_a", "_b");

            second
                .Should()
                .BeEquivalentTo(first, Strictly);

            second.StepInstructions[^1]
                .Should()
                .BeSameAs(first.StepInstructions[^1]);
        }

        private void ShouldSerializeAsOnAFreshEnvironment(Func<IGremlinQuerySource, IGremlinQueryBase> queryFactory)
        {
            var uncached = Serialize(queryFactory(_g));
            var cached = Serialize(queryFactory(_g));

            cached
                .Should()
                .BeEquivalentTo(Serialize(queryFactory(CreateQuerySource())), Strictly);

            cached.StepInstructions[^1]
                .Should()
                .BeSameAs(uncached.StepInstructions[^1]);
        }

        private IGremlinQueryBase StepLabelQuery() => _g
            .V<RichVertex>()
            .As((__, stepLabel1) => __
                .Out()
                .As((__, stepLabel2) => __
                    .Select(stepLabel1, stepLabel2)));

        private static IProjectDynamicResult TupleOfOutAndId(IProjectBuilder<IVertexGremlinQuery<RichVertex>, RichVertex> builder) => builder
            .ToDynamic()
            .By("out", __ => __.Out())
            .By("id", __ => __.Id());

        private static IEnumerable<object?> AsLabelsOf(Bytecode bytecode) => bytecode.StepInstructions
            .Where(static instruction => instruction.OperatorName == "as")
            .Select(static instruction => instruction.Arguments[0]);

        private static Bytecode Serialize(IGremlinQueryBase query) => SerializeWith(query.AsAdmin().Environment.Serializer, query);

        private static Bytecode SerializeWith(ITransformer serializer, IGremlinQueryBase query) => serializer
            .TransformTo<Bytecode>()
            .From(query, query.AsAdmin().Environment);

        private static EquivalencyAssertionOptions<Bytecode> Strictly(EquivalencyAssertionOptions<Bytecode> options) => options
            .ComparingByMembers<Bytecode>()
            .ComparingByMembers<Instruction>()
            .WithStrictOrdering()
            .AllowingInfiniteRecursion();

        private static IGremlinQuerySource CreateQuerySource() => g
            .ConfigureEnvironment(static env => env
                .UseModel(GraphModel.FromBaseTypes<Vertex, Edge>()));
    }
}
