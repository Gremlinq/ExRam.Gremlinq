using System.Collections.Immutable;

using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Projections;
using ExRam.Gremlinq.Core.Steps;
using ExRam.Gremlinq.Tests.Entities;
using FluentAssertions;
using Gremlin.Net.Process.Traversal;
using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Core.Tests
{
    public class GremlinQueryTests
    {
        private static readonly IReadOnlyDictionary<string, (Func<IGremlinQuery<int>, IGremlinQueryBase> Operator, AsNumberStep Step)> AsNumberOperators = new Dictionary<string, (Func<IGremlinQuery<int>, IGremlinQueryBase>, AsNumberStep)>
        {
            [nameof(IGremlinQueryBase.AsSByte)] = (query => query.AsSByte(), AsNumberStep.SByte),
            [nameof(IGremlinQueryBase.AsInt16)] = (query => query.AsInt16(), AsNumberStep.Int16),
            [nameof(IGremlinQueryBase.AsInt32)] = (query => query.AsInt32(), AsNumberStep.Int32),
            [nameof(IGremlinQueryBase.AsInt64)] = (query => query.AsInt64(), AsNumberStep.Int64),
            [nameof(IGremlinQueryBase.AsSingle)] = (query => query.AsSingle(), AsNumberStep.Single),
            [nameof(IGremlinQueryBase.AsDouble)] = (query => query.AsDouble(), AsNumberStep.Double),
            [nameof(IGremlinQueryBase.AsBigInteger)] = (query => query.AsBigInteger(), AsNumberStep.BigInteger),
            [nameof(IGremlinQueryBase.AsDecimal)] = (query => query.AsDecimal(), AsNumberStep.Decimal)
        };

        private readonly IGremlinQuerySource _g;

        public GremlinQueryTests()
        {
            _g = g
                .ConfigureEnvironment(_ => _
                    .UseModel(GraphModel.FromBaseTypes<Vertex, Edge>()));
        }

        [Fact]
        public void ChangeQueryType_to_IGremlinQuerySource() => _g
            .V()
            .AsAdmin()
            .ChangeQueryType<IGremlinQuerySource>()
            .Should()
            .NotBeNull();

        [Fact]
        public void AsAdmin_AddStep() => _g
            .V()
            .AsAdmin()
            .AddStep<IGremlinQuerySource>(
                new InjectStep(ImmutableArray<object>.Empty.Add(0)),
                _ => _.Fold())
            .Should()
            .NotBeNull();

        [Fact]
        public void AsAdmin_AddSteps() => _g
            .V()
            .AsAdmin()
            .AddSteps<IGremlinQuery<object>>([new InjectStep(ImmutableArray<object>.Empty.Add(0)), FoldStep.Instance])
            .Should()
            .NotBeNull();

        [Fact]
        public Task AsAdmin_ConfigureMetadata() => Verify(_g
            .V()
            .AsAdmin()
            .ConfigureMetadata<IGremlinQuerySource>(dict => dict.SetItem("key", "value"))
            .AsAdmin()
            .Metadata);

        [Fact]
        public Task AsAdmin_ConfigureMetadata_On_GremlinQuerySource() => Verify(_g
                .AsAdmin()
                .ConfigureMetadata<IGremlinQuerySource>(dict => dict.SetItem("key", "value"))
                .AsAdmin()
                .Metadata);

        [Fact]
        public void ChangeQueryType_optimizes()
        {
            var query = _g
                .V<RichVertex>();

            query.AsAdmin().ChangeQueryType<IVertexGremlinQuery<RichVertex>>()
                .Should()
                .BeSameAs(query);

            query.AsAdmin().ChangeQueryType<IGremlinQuery<RichVertex>>()
                .Should()
                .BeSameAs(query);

            query.AsAdmin().ChangeQueryType<IGremlinQueryBase>()
                .Should()
                .BeSameAs(query);

            query.AsAdmin().ChangeQueryType<IVertexGremlinQuery<object>>()
                .Should()
                .NotBeSameAs(query);

            query.AsAdmin().ChangeQueryType<IEdgeGremlinQuery<object>>()
                .Should()
                .NotBeSameAs(query);
        }

        [Fact]
        public void ChangeQueryType_takes_array_element_types_into_account()
        {
            var query = _g
                .V<RichVertex>();

            query.AsAdmin().ChangeQueryType<IGremlinQueryBase<RichVertex[]>>()
                .Should()
                .BeAssignableTo<IArrayGremlinQueryBase<RichVertex>>();
        }

        [Fact]
        public async Task ForceVertex_has_correct_semantics() => await Verify(_g
            .V<RichVertex>()
            .Count()
            .ForceVertex()
            .ToTraversal()
            .Projection);

        [Fact]
        public void Discard_adds_NoneStep_below_TinkerPop_3_8() => _g
            .V()
            .Discard()
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeSameAs(NoneStep.Instance);

        [Fact]
        public void Discard_adds_DiscardStep_from_TinkerPop_3_8() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .V()
            .Discard()
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeSameAs(DiscardStep.Instance);

        [Fact]
        public void Discard_adds_NoneStep_for_a_range_from_TinkerPop_3_7_7_to_3_8_2() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_7_7, TinkerPopVersions.V3_8_2)))
            .V()
            .Discard()
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeSameAs(NoneStep.Instance);

        [Fact]
        public void Disjoint_labels_serialize_as_discard_from_TinkerPop_3_8()
        {
            var query = _g
                .ConfigureEnvironment(environment => environment
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
                .V()
                .AsAdmin()
                .AddStep<IVertexGremlinQuery<object>>(new HasLabelStep(["Person"]))
                .AsAdmin()
                .AddStep<IVertexGremlinQuery<object>>(new HasLabelStep(["Company"]));

            var environment = query.AsAdmin().Environment;

            environment.Serializer
                .TransformTo<Bytecode>()
                .From(query, environment)
                .StepInstructions
                .Select(instruction => instruction.OperatorName)
                .Should()
                .Contain("discard")
                .And
                .NotContain("hasLabel")
                .And
                .NotContain("none");
        }

        [Fact]
        public void Where_on_the_id_adds_HasTraversalStep_below_TinkerPop_3_8() => _g
            .V<RichVertex>()
            .Where(x => x.Id, _ => _.Fold())
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<HasTraversalStep>()
            .Which
            .Key
            .Should()
            .Be(new Key(T.Id));

        [Fact]
        public void Where_on_the_id_filters_by_id_from_TinkerPop_3_8() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .V<RichVertex>()
            .Where(x => x.Id, _ => _.Fold())
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<WhereTraversalStep>()
            .Which
            .Traversal
            .Steps
            .ToArray()
            .Should()
            .Equal(IdStep.Instance, FoldStep.Instance);

        [Fact]
        public void Where_on_the_label_adds_HasTraversalStep_below_TinkerPop_3_8() => _g
            .V<RichVertex>()
            .Where(x => x.Label, _ => _.Fold())
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<HasTraversalStep>()
            .Which
            .Key
            .Should()
            .Be(new Key(T.Label));

        [Fact]
        public void Where_on_the_label_filters_by_label_from_TinkerPop_3_8() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .V<RichVertex>()
            .Where(x => x.Label, _ => _.Fold())
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<WhereTraversalStep>()
            .Which
            .Traversal
            .Steps
            .ToArray()
            .Should()
            .Equal(LabelStep.Instance, FoldStep.Instance);

        [Fact]
        public void Where_on_a_member_with_key_T_key_filters_by_its_values_from_TinkerPop_3_8() => _g
            .ConfigureEnvironment(environment => environment
                .UseModel(GraphModel
                    .FromBaseTypes<Vertex, Edge>()
                    .ConfigureVertices(model => model
                        .ConfigureMetadata(
                            typeof(RichVertex).GetProperty(nameof(RichVertex.Age))!,
                            metadata => new MemberMetadata(T.Key, metadata.SerializationBehaviour))))
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .V<RichVertex>()
            .Where(x => x.Age, _ => _.Fold())
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<WhereTraversalStep>()
            .Which
            .Traversal[0]
            .Should()
            .BeOfType<ValuesStep>()
            .Which
            .Keys
            .Should()
            .Equal("key");

        [Fact]
        public void Lower_chain_from_value() => _g
            .Inject(0)
            .Lower();

        [Fact]
        public void Lower_chain_from_untyped_vertex() => _g
            .V()
            .Lower()
            .Lower()
            .Lower();

        [Fact]
        public void Lower_chain_from_typed_vertex() => _g
            .V<RichVertex>()
            .Lower()
            .Lower()
            .Lower();

        [Fact]
        public void Lower_chain_from_untyped_edge() => _g
            .E()
            .Lower()
            .Lower()
            .Lower();

        [Fact]
        public void Lower_chain_from_typed_edge() => _g
            .E<RichEdge>()
            .Lower()
            .Lower()
            .Lower();

        [Fact]
        public void Lower_chain_from_array() => _g
            .Inject(0)
            .Fold()
            .Lower();

        [Fact]
        public void Properties_on_id_throws() => _g
            .V<Vertex>()
            .Invoking(_ => _
                .Properties(x => x.Id!))
            .Should()
            .Throw<ExpressionNotSupportedException>();

        [Fact]
        public void No_parameterless_non_generic_method_throws()
        {
            var query = _g
                .Inject(0);

            query
                .GetType()
                .GetMethods(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                .Where(method => method.GetParameters().Length == 0)
                .Where(method => !method.IsGenericMethod)
                // The asNumber() operators throw on purpose below TinkerPop 3.8, the default range; AsNumber_operators_throw_below_TinkerPop_3_8 covers them.
                .Where(method => !AsNumberOperators.ContainsKey(method.Name.Split('.')[^1]))
                .Select(method => method
                    .Invoke(query, null))
                .Invoking(_ => _
                    .ToArray())
                .Should()
                .NotThrow();
        }

        [Fact]
        public void Order_by_traversal_through_the_builder_without_element_type()
        {
            IGremlinQueryBaseRec<IVertexGremlinQuery<RichVertex>> query = _g.V<RichVertex>();

            query
                .Order(b => b.By(__ => __.Out()))
                .Debug()
                .Should()
                .StartWith("g.V().hasLabel('RichVertex').order().by(__.out(),asc).");
        }

        [Fact]
        public void Order_by_traversal_descending_through_the_builder_without_element_type()
        {
            IGremlinQueryBaseRec<IVertexGremlinQuery<RichVertex>> query = _g.V<RichVertex>();

            query
                .Order(b => b.ByDescending(__ => __.Out()))
                .Debug()
                .Should()
                .StartWith("g.V().hasLabel('RichVertex').order().by(__.out(),desc).");
        }

        [Fact]
        public void Concat_traversal_array_on_a_string_query() => _g
            .Inject("a")
            .Concat(new Func<IStringGremlinQuery<string>, IGremlinQueryBase<string>>[] { __ => __.Constant("b") })
            .Debug()
            .Should()
            .Be("g.inject('a').concat(__.constant('b'))");

        [Fact]
        public void Project_dynamic_by_name_and_traversal() => _g
            .V<RichVertex>()
            .Project(p => p
                .ToDynamic()
                .By("out", __ => __.Out()))
            .Debug()
            .Should()
            .StartWith("g.V().hasLabel('RichVertex').project('out').by(__.out()).");

        [Fact]
        public void Project_dynamic_with_empty_projection_protection() => _g
            .V<RichVertex>()
            .Project(p => p
                .WithEmptyProjectionProtection()
                .ToDynamic()
                .By("out", __ => __.Out()))
            .Debug()
            .Should()
            .StartWith("g.V().hasLabel('RichVertex').project('out').by(__.out().limit(1).fold()).map(__.unfold().group().by(__.select(keys)).by(__.select(values).unfold())).");

        [Fact]
        public void Project_dynamic_by_name_and_member_expression() => _g
            .V<RichVertex>()
            .Project(p => p
                .ToDynamic()
                .By("age", x => x.Age))
            .Debug()
            .Should()
            .StartWith("g.V().hasLabel('RichVertex').project('age').by('Age')");

        [Fact]
        public void ChangeQueryType_to_array_query() => _g
            .V()
            .AsAdmin()
            .ChangeQueryType<IGremlinQuery<int[]>>()
            .Should()
            .NotBeNull();

        [Fact]
        public void ChangeQueryType_to_unsupported_generic_type_throws() => _g
            .V()
            .AsAdmin()
            .Invoking(admin => admin.ChangeQueryType<IUnsupportedQuery<int>>())
            .Should()
            .Throw<NotSupportedException>();

        [Fact]
        public void ChangeQueryType_to_unsupported_type_throws() => _g
            .V()
            .AsAdmin()
            .Invoking(admin => admin.ChangeQueryType<IUnsupportedQuery>())
            .Should()
            .Throw<NotSupportedException>();

        [Fact]
        public void Coalesce_leaves_a_failing_branch_out_of_the_projection() => _g
            .V<RichVertex>()
            .Coalesce(
                __ => __.Where(x => x.Age == 36),
                __ => __.Fail("No vertex of age 36"))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Vertex);

        [Fact]
        public Task Coalesce_drops_the_branches_after_an_identity_branch() => Verify(_g
            .V<RichVertex>()
            .Coalesce(
                __ => __.Where(x => x.Age == 36),
                __ => __,
                __ => __.Fail())
            .Debug());

        [Fact]
        public Task Coalesce_with_a_leading_identity_branch_is_a_coalesce_of_the_identity() => Verify(_g
            .V<RichVertex>()
            .Coalesce(
                __ => __,
                __ => __.Fail())
            .Debug());

        [Fact]
        public Task Coalesce_leaves_the_branches_after_an_identity_branch_out_of_the_projection() => Verify(_g
            .V<RichVertex>()
            .Coalesce(
                __ => __,
                __ => __.OutE())
            .Debug());

        [Fact]
        public void Coalesce_of_unproductive_branches_only_projects_to_Empty() => _g
            .V<RichVertex>()
            .Coalesce(
                __ => __.OutE().Discard(),
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Empty);

        [Fact]
        public void Property_after_Coalesce_with_a_failing_branch_has_cardinality_single() => _g
            .V<RichVertex>(1)
            .Coalesce(
                __ => __.Where(x => x.Age == 36),
                __ => __.Fail("No vertex of age 36"))
            .Property(x => x.Age, 37)
            .AsAdmin()
            .Steps[^1]
            .Should()
            .BeOfType<PropertyStep.ByKeyStep>()
            .Which
            .Cardinality
            .Should()
            .Be(Cardinality.Single);

        [Fact]
        public void Union_leaves_a_failing_branch_out_of_the_projection() => _g
            .V<RichVertex>()
            .Union(
                __ => __.OutE(),
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Edge);

        [Fact]
        public void Union_of_unproductive_branches_only_projects_to_Empty() => _g
            .V<RichVertex>()
            .Union(
                __ => __.OutE().Discard(),
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Empty);

        [Fact]
        public void Choose_leaves_a_failing_false_branch_out_of_the_projection() => _g
            .V<RichVertex>()
            .Choose<IGremlinQueryBase>(
                __ => __.Out(),
                __ => __.OutE(),
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Edge);

        [Fact]
        public void Choose_leaves_a_failing_true_branch_out_of_the_projection() => _g
            .V<RichVertex>()
            .Choose<IGremlinQueryBase>(
                __ => __.Out(),
                __ => __.Fail(),
                __ => __.OutE())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Edge);

        [Fact]
        public void Choose_leaves_a_discarding_branch_out_of_the_projection() => _g
            .V<RichVertex>()
            .Choose<IGremlinQueryBase>(
                __ => __.Out(),
                __ => __.OutE(),
                __ => __.Out().Discard())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Edge);

        [Fact]
        public void Choose_of_unproductive_branches_only_takes_the_lowest_projection_of_both() => _g
            .V<RichVertex>()
            .Choose<IGremlinQueryBase>(
                __ => __.Out(),
                __ => __.OutE().Discard(),
                __ => __.Out().Discard())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.EdgeOrVertex);

        [Fact]
        public void Choose_with_a_failing_true_branch_only_keeps_the_outer_projection() => _g
            .V<RichVertex>()
            .Choose(
                __ => __.Out(),
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Vertex);

        [Fact]
        public void Choose_between_the_identity_and_a_failing_branch_keeps_the_outer_projection() => _g
            .V<RichVertex>()
            .Choose<IGremlinQueryBase>(
                __ => __.Out(),
                __ => __,
                __ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Vertex);

        [Fact]
        public void Choose_builder_leaves_an_unproductive_choice_traversal_out_of_the_projection() => _g
            .Inject(36)
            .Choose(c => c
                .On(__ => __.Fail())
                .Case<IGremlinQueryBase>(36, __ => __.Constant(37))
                .Default(__ => __.Constant(38)))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Value);

        [Fact]
        public void Choose_builder_leaves_an_unproductive_case_out_of_the_projection() => _g
            .Inject(36)
            .Choose(c => c
                .On(__ => __.Identity())
                .Case<IGremlinQueryBase>(36, __ => __.Fold().Discard())
                .Default(__ => __.Constant(38)))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Value);

        [Fact]
        public void Choose_builder_leaves_an_unproductive_default_out_of_the_projection() => _g
            .Inject(36)
            .Choose(c => c
                .On(__ => __.Identity())
                .Case<IGremlinQueryBase>(36, __ => __.Constant(37))
                .Default(__ => __.Fail()))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Value);

        [Fact]
        public void Fail_projects_to_Empty() => _g
            .V<RichVertex>()
            .Fail()
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Empty);

        [Fact]
        public void Fail_of_an_untyped_query_projects_to_Empty() => ((IGremlinQueryBase)_g
            .V<RichVertex>())
            .Fail("x")
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Empty);

        [Fact]
        public Task Fail_leaves_the_outer_projection_out_of_the_query() => Verify(_g
            .V<RichVertex>()
            .Fail("x")
            .Debug());

        [Fact]
        public Task Coalesce_with_a_failing_branch_keeps_the_outer_projection() => Verify(_g
            .V<RichVertex>()
            .Coalesce(
                __ => __.Out().OfType<RichVertex>(),
                __ => __.Fail())
            .Debug());

        [Fact]
        public Task Union_with_a_failing_branch_keeps_the_outer_projection() => Verify(_g
            .V<RichVertex>()
            .Union(
                __ => __.Out().OfType<RichVertex>(),
                __ => __.Fail())
            .Debug());

        [Fact]
        public Task Coalesce_with_a_discarding_branch_keeps_the_outer_projection() => Verify(_g
            .V<RichVertex>()
            .Coalesce(
                __ => __.Out().OfType<RichVertex>(),
                __ => __.Out().OfType<RichVertex>().Discard())
            .Debug());

        [Fact]
        public Task Union_with_a_discarding_branch_keeps_the_outer_projection() => Verify(_g
            .V<RichVertex>()
            .Union(
                __ => __.Out().OfType<RichVertex>(),
                __ => __.Out().OfType<RichVertex>().Discard())
            .Debug());

        [Fact]
        public Task Discard_leaves_the_outer_projection_out_of_the_query() => Verify(_g
            .V<RichVertex>()
            .Out()
            .OfType<RichVertex>()
            .Discard()
            .Debug());

        [Fact]
        public void Optional_with_a_failing_branch_keeps_the_projection_of_the_query() => _g
            .V<RichVertex>()
            .Optional(__ => __.Fail())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Vertex);

        [Fact]
        public Task Optional_with_a_filtered_failing_branch_keeps_the_outer_projection() => Verify(_g
            .V<RichVertex>()
            .Optional(__ => __
                .Where(x => x.Age < 18)
                .Fail("too young"))
            .Debug());

        [Fact]
        public void Optional_with_a_productive_branch_keeps_its_projection() => _g
            .V<RichVertex>()
            .Optional(__ => __.Out().OfType<RichVertex>())
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Vertex);

        [Theory]
        [InlineData(nameof(IGremlinQueryBase.AsSByte))]
        [InlineData(nameof(IGremlinQueryBase.AsInt16))]
        [InlineData(nameof(IGremlinQueryBase.AsInt32))]
        [InlineData(nameof(IGremlinQueryBase.AsInt64))]
        [InlineData(nameof(IGremlinQueryBase.AsSingle))]
        [InlineData(nameof(IGremlinQueryBase.AsDouble))]
        [InlineData(nameof(IGremlinQueryBase.AsBigInteger))]
        [InlineData(nameof(IGremlinQueryBase.AsDecimal))]
        public void AsNumber_operators_throw_below_TinkerPop_3_8(string operatorName) => _g
            .Invoking(g => AsNumberOperators[operatorName].Operator(g.Inject(36)))
            .Should()
            .Throw<NotSupportedException>()
            .WithMessage($"{operatorName}() needs a server of TinkerPop 3.8 or higher, which knows asNumber(). The lowest version of the server compatibility range (3.7.1 to 3.7.7) is below 3.8. Configure a range from 3.8 on with ConfigureServerCompatibilityRange(…).");

        [Theory]
        [InlineData(nameof(IGremlinQueryBase.AsSByte))]
        [InlineData(nameof(IGremlinQueryBase.AsInt16))]
        [InlineData(nameof(IGremlinQueryBase.AsInt32))]
        [InlineData(nameof(IGremlinQueryBase.AsInt64))]
        [InlineData(nameof(IGremlinQueryBase.AsSingle))]
        [InlineData(nameof(IGremlinQueryBase.AsDouble))]
        [InlineData(nameof(IGremlinQueryBase.AsBigInteger))]
        [InlineData(nameof(IGremlinQueryBase.AsDecimal))]
        public void AsNumber_operators_throw_for_a_range_spanning_TinkerPop_3_8(string operatorName) => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_7_7, TinkerPopVersions.V3_8_2)))
            .Invoking(g => AsNumberOperators[operatorName].Operator(g.Inject(36)))
            .Should()
            .Throw<NotSupportedException>()
            .WithMessage($"{operatorName}() needs a server of TinkerPop 3.8 or higher, which knows asNumber(). The lowest version of the server compatibility range (3.7.7 to 3.8.2) is below 3.8. Configure a range from 3.8 on with ConfigureServerCompatibilityRange(…).");

        [Theory]
        [InlineData(nameof(IGremlinQueryBase.AsSByte))]
        [InlineData(nameof(IGremlinQueryBase.AsInt16))]
        [InlineData(nameof(IGremlinQueryBase.AsInt32))]
        [InlineData(nameof(IGremlinQueryBase.AsInt64))]
        [InlineData(nameof(IGremlinQueryBase.AsSingle))]
        [InlineData(nameof(IGremlinQueryBase.AsDouble))]
        [InlineData(nameof(IGremlinQueryBase.AsBigInteger))]
        [InlineData(nameof(IGremlinQueryBase.AsDecimal))]
        public void AsNumber_operators_add_their_step_from_TinkerPop_3_8(string operatorName)
        {
            var (op, expectedStep) = AsNumberOperators[operatorName];

            var steps = op(_g
                .ConfigureEnvironment(environment => environment
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_0, TinkerPopVersions.V3_8_2)))
                .Inject(36))
                .AsAdmin()
                .Steps;

            steps[^1]
                .Should()
                .BeSameAs(expectedStep);
        }

        [Fact]
        public void Choose_with_an_unproductive_case_throws_below_TinkerPop_3_8() => _g
            .Invoking(g => g
                .Inject(1, 2, 3)
                .Choose(_ => _
                    .On(__ => __.Where(x => x < 3))
                    .Case(1, __ => __.Constant("one"))
                    .Unproductive(__ => __.Constant("unproductive"))))
            .Should()
            .Throw<NotSupportedException>()
            .Which
            .Message
            .Should()
            .Contain("3.7.1 to 3.7.7");

        [Fact]
        public void Choose_with_an_unproductive_case_throws_for_a_range_spanning_TinkerPop_3_8() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_7_7, TinkerPopVersions.V3_8_2)))
            .Invoking(g => g
                .Inject(1, 2, 3)
                .Choose(_ => _
                    .On(__ => __.Where(x => x < 3))
                    .Case(1, __ => __.Constant("one"))
                    .Unproductive(__ => __.Constant("unproductive"))))
            .Should()
            .Throw<NotSupportedException>()
            .Which
            .Message
            .Should()
            .Contain("3.7.7 to 3.8.2");

        [Fact]
        public void Choose_with_an_unproductive_case_adds_it_instead_of_fail_from_TinkerPop_3_8()
        {
            var steps = _g
                .ConfigureEnvironment(environment => environment
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
                .Inject(1, 2, 3)
                .Choose(_ => _
                    .On(__ => __.Where(x => x < 3))
                    .Case(1, __ => __.Constant("one"))
                    .Unproductive(__ => __.Constant("unproductive")))
                .AsAdmin()
                .Steps;

            OptionShouldBe(steps[^2], null, step => step.Should().BeOfType<DiscardStep>());

            OptionShouldBe(steps[^1], Pick.Unproductive, step => step.Should().BeOfType<ConstantStep>().Which.Value.Should().Be("unproductive"));

            AllSteps(steps)
                .Should()
                .NotContainItemsAssignableTo<FailStep>();
        }

        [Fact]
        public void Choose_with_a_default_and_an_unproductive_case_adds_no_discarding_default_from_TinkerPop_3_8()
        {
            var steps = _g
                .ConfigureEnvironment(environment => environment
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
                .Inject(1, 2, 3)
                .Choose(_ => _
                    .On(__ => __.Where(x => x < 3))
                    .Case(1, __ => __.Constant("one"))
                    .Default(__ => __.Constant("other"))
                    .Unproductive(__ => __.Constant("unproductive")))
                .AsAdmin()
                .Steps;

            OptionShouldBe(steps[^2], null, step => step.Should().BeOfType<ConstantStep>().Which.Value.Should().Be("other"));

            OptionShouldBe(steps[^1], Pick.Unproductive, step => step.Should().BeOfType<ConstantStep>().Which.Value.Should().Be("unproductive"));

            steps
                .Steps
                .ToArray()
                .OfType<OptionTraversalStep>()
                .SelectMany(step => step.OptionTraversal.Steps.ToArray())
                .Should()
                .NotContainItemsAssignableTo<DiscardStep>();
        }

        [Fact]
        public void Choose_with_only_an_unproductive_case_adds_a_discarding_default_from_TinkerPop_3_8()
        {
            var steps = _g
                .ConfigureEnvironment(environment => environment
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
                .Inject(1, 2, 3)
                .Choose(_ => _
                    .On(__ => __.Where(x => x < 3))
                    .Unproductive(__ => __.Constant("unproductive")))
                .AsAdmin()
                .Steps;

            steps
                .Steps[1..]
                .ToArray()
                .Should()
                .SatisfyRespectively(
                    step => step
                        .Should()
                        .BeOfType<ChooseOptionTraversalStep>(),
                    step => OptionShouldBe(step, null, optionStep => optionStep.Should().BeOfType<DiscardStep>()),
                    step => OptionShouldBe(step, Pick.Unproductive, optionStep => optionStep.Should().BeOfType<ConstantStep>().Which.Value.Should().Be("unproductive")));
        }

        [Fact]
        public void Choose_builder_lowers_the_projection_by_the_unproductive_case() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .V<RichVertex>()
            .Choose(c => c
                .On(__ => __.Constant(1).Fail())
                .Case<IGremlinQueryBase>(1, __ => __.Out())
                .Unproductive(__ => __.OutE()))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.EdgeOrVertex);

        [Fact]
        public void Choose_builder_leaves_a_failing_unproductive_case_out_of_the_projection() => _g
            .ConfigureEnvironment(environment => environment
                .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)))
            .Inject(36)
            .Choose(c => c
                .On(__ => __.Identity())
                .Case<IGremlinQueryBase>(36, __ => __.Constant(37))
                .Unproductive(__ => __.Fail()))
            .ToTraversal()
            .Projection
            .Should()
            .BeSameAs(Projection.Value);

        private static void OptionShouldBe(Step step, object? guard, Action<Step> verifyOptionStep)
        {
            var optionTraversalStep = step
                .Should()
                .BeOfType<OptionTraversalStep>()
                .Which;

            optionTraversalStep
                .Guard
                .Should()
                .Be(guard);

            verifyOptionStep(optionTraversalStep
                .OptionTraversal
                .Steps
                .ToArray()
                .Should()
                .ContainSingle()
                .Which);
        }

        private static IEnumerable<Step> AllSteps(Traversal traversal)
        {
            foreach (var step in traversal.Steps.ToArray())
            {
                yield return step;

                if (step is OptionTraversalStep optionStep)
                {
                    foreach (var innerStep in AllSteps(optionStep.OptionTraversal))
                        yield return innerStep;
                }
                else if (step is ChooseOptionTraversalStep chooseStep)
                {
                    foreach (var innerStep in AllSteps(chooseStep.Traversal))
                        yield return innerStep;
                }
            }
        }

        private interface IUnsupportedQuery : IStartGremlinQuery
        {
        }

        private interface IUnsupportedQuery<T> : IStartGremlinQuery
        {
        }
    }
}
