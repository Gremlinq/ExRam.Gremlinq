using System.Collections.Immutable;
using System.ComponentModel;
using System.Globalization;
using ExRam.Gremlinq.Core.GraphElements;
using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Steps;
using ExRam.Gremlinq.Tests.Entities;
using ExRam.Gremlinq.Tests.Infrastructure.Projections;
using static ExRam.Gremlinq.Core.Transformation.ConverterFactory;
using ExRam.Gremlinq.Core;
using FluentAssertions;

namespace ExRam.Gremlinq.Tests.Infrastructure
{
    public abstract class QueryExecutionTestsBase : GremlinqTestBase
    {
        protected sealed class VertexWithStringId
        {
            public string? Id { get; init; }

            public string PartitionKey { get; } = nameof(PartitionKey);
        }

        protected sealed class EdgeWithStringId
        {
            public string? Id { get; }
        }

        private static readonly string Id = "id";

        protected readonly IGremlinQuerySource _g;

        protected QueryExecutionTestsBase(GremlinqFixture fixture, GremlinQueryVerifier verifier) : base(verifier)
        {
            _g = fixture.GetQuerySource();
        }

        protected virtual object GetId(long n) => n;

        [Fact]
        public virtual SettingsTask AddDate_1_day() => _g
            .Inject(1690934400000)
            .AsDate()
            .Add(TimeSpan.FromDays(1))
            .Verify();

        [Fact]
        public virtual SettingsTask AddDate_1_day_2_hours_3_minutes_4_seconds() => _g
            .Inject(1690934400000)
            .AsDate()
            .Add(new TimeSpan(1, 2, 3, 4))
            .Verify();

        [Fact]
        public virtual SettingsTask AddDate_1_day_2_hours_3_minutes_4_seconds_through_extension() => _g
            .Inject(DateTimeOffset.Parse("2023-08-02T00:00:00Z"))
            .Add(new TimeSpan(1, 2, 3, 4))
            .Verify();

        [Fact]
        public virtual SettingsTask AddDate_1_hour() => _g
            .Inject(1690934400000)
            .AsDate()
            .Add(TimeSpan.FromHours(1))
            .Verify();

        [Fact]
        public virtual SettingsTask AddDate_1_minute() => _g
            .Inject(1690934400000)
            .AsDate()
            .Add(TimeSpan.FromMinutes(1))
            .Verify();

        [Fact]
        public virtual SettingsTask AddDate_1_second() => _g
            .Inject(1690934400000)
            .AsDate()
            .Add(TimeSpan.FromSeconds(1))
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_from_StepLabel() => _g
            .AddV(new MetaPropertyVertex { CountryCallingCode = "+49" })
            .As((_, c) => _
                .AddV(new SimpleVertex { IetfLanguageTag = "en" })
                .AddE<EmptyEdge>()
                .From(c))
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_from_to()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .AddE(new RichEdge { From = now, To = now, Role = "Admin" })
                .From(__ => __
                    .AddV(new RichVertex
                    {
                        Age = 43
                    }))
                .To(__ => __
                    .AddV<SiblingVertex>())
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddE_from_traversal()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);

            return _g
                .AddV(new RichVertex
                {
                    Name = "Bob",
                    RegistrationDate = now
                })
                .AddE(new PropertyEdge())
                .From(__ => __
                    .V<MetaPropertyVertex>()
                    .Where(t => t.CountryCallingCode == "+49"))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddE_InV() => _g
            .AddV<RichVertex>()
            .AddE<PropertyEdge>()
            .To(__ => __
                .AddV<MetaPropertyVertex>())
            .InV()
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_OutV() => _g
            .AddV<RichVertex>()
            .AddE<PropertyEdge>()
            .To(__ => __
                .AddV<MetaPropertyVertex>())
            .OutV()
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_property() => _g
            .AddV<RichVertex>()
            .AddE(new PropertyEdge
            {
                Since = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero)
            })
            .To(__ => __
                .AddV<MetaPropertyVertex>())
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_to_from()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .AddE(new RichEdge { From = now, To = now, Role = "Admin" })
                .To(__ => __.AddV<SiblingVertex>())
                .From(__ => __.AddV<RichVertex>())
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddE_to_StepLabel() => _g
            .AddV(new SimpleVertex { IetfLanguageTag = "en" })
            .As((_, l) => _
                .AddV(new MetaPropertyVertex { CountryCallingCode = "+49" })
                .AddE<EmptyEdge>()
                .To(l))
            .Verify();

        [Fact]
        public virtual SettingsTask AddE_to_traversal()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);

            return _g
                .AddV(new RichVertex
                {
                    Name = "Bob",
                    RegistrationDate = now
                })
                .AddE(new PropertyEdge())
                .To(__ => __
                    .V<MetaPropertyVertex>()
                    .Where(t => t.CountryCallingCode == "+49"))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddE_With_Ignored()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureEdges(edges => edges
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreAlways(p => p.From)
                                .IgnoreAlways(p => p.Role)))))
                .AddE(new RichEdge { From = now, To = now, Role = "Admin" })
                .From(__ => __.AddV<RichVertex>())
                .To(__ => __.AddV<SiblingVertex>())
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddV() => _g
            .AddV(new SimpleVertex { IetfLanguageTag = "en" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_ignores_label() => _g
            .AddV(new SimpleVertex { Label = "SimpleVertex" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_TimeFrame() => _g
            .AddV(new ScalarVertex
            {
                StartTime = TimeSpan.FromHours(8),
                Duration = TimeSpan.FromHours(2)
            })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_byte_array_property() => _g
            .AddV(new RichVertex
            {
                Image = [1, 2, 3, 4, 5, 6, 7, 8]
            })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_enum_property() => _g
            .AddV(new RichVertex { Enum = SomeEnum.One })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_With_Ignored()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreAlways(p => p.Age)
                                .IgnoreAlways(p => p.Enum)))))
                .AddV(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddV_with_ignored_id_property() => _g
            .ConfigureEnvironment(env => env
                .ConfigureModel(model => model
                    .ConfigureVertices(_ => _
                        .ConfigureElement<SimpleVertex>(conf => conf
                            .IgnoreOnAdd(p => p.Id)))))
            .AddV(new SimpleVertex { Id = 300, IetfLanguageTag = "en" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_ignored_property() => _g
            .ConfigureEnvironment(env => env
                .ConfigureModel(model => model
                    .ConfigureVertices(_ => _
                        .ConfigureElement<SimpleVertex>(conf => conf
                            .IgnoreOnAdd(p => p.IetfLanguageTag)))))
            .AddV(new SimpleVertex { IetfLanguageTag = "en" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_Meta_with_properties() => _g
            .AddV(new MetaPropertyVertex
            {
                Name = new VertexProperty<string>("GER")
                {
                    Properties = new Dictionary<string, object>
                    {
                        { "de", "Deutschland" },
                        { "en", "Germany" }
                    }
                }
            })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_Meta_without_properties() => _g
            .AddV(new MetaPropertyVertex { Name = "GER" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_MetaModel() => _g
            .AddV(new SiblingVertex
            {
                Locations =
                [
                    new VertexProperty<string, MetaModel>("Aachen")
                    {
                        Properties = new MetaModel
                        {
                            ValidFrom = new DateTimeOffset(2019, 01, 01, 01, 00, 00, TimeSpan.Zero)
                        }
                    }
                ]
            })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_multi_property() => _g
            .AddV(new SiblingVertex { PhoneNumbers = ["+4912345", "+4923456"] })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_nulls() => _g
            .AddV(new SimpleVertex())
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_overridden_name() => _g
            .ConfigureEnvironment(env => env
                .ConfigureModel(model => model
                    .ConfigureVertices(propModel => propModel
                        .ConfigureElement<SimpleVertex>(conf => conf
                            .ConfigureName(x => x.IetfLanguageTag, "lang")))))
            .AddV(new SimpleVertex { IetfLanguageTag = "en" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .AddV(new RichVertex { Id = GetId(1000) })
                .AddE(new RichEdge { Id = GetId(1002), From = now })
                .To(__ => __
                    .AddV(new RichVertex { Id = GetId(1001) }))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_edges()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .AddV(new SiblingVertex { Id = GetId(1003), Name = "MyCompany" })
                .As((_, company) => _
                    .SideEffect(__ => __
                        .V<RichVertex>(GetId(1001))
                        .AddE(new RichEdge { Id = GetId(1004), From = now })
                        .To(company))
                    .SideEffect(__ => __
                        .V<RichVertex>(GetId(1001))
                        .AddE(new PropertyEdge { Id = GetId(1005) })
                        .To(company)))
                .SideEffect(__ => __
                    .V<RichVertex>(GetId(1000))
                    .AddE(new EmptyEdge { Id = GetId(1007) })
                    .From(__ => __
                        .AddV(new SimpleVertex { Id = GetId(1006) })))
                .SideEffect(__ => __
                    .AddV(new SimpleVertex { Id = GetId(1008) })
                    .As((_, first) => _
                        .AddE(new EmptyEdge { Id = GetId(1010) })
                        .To(__ => __
                            .AddV(new SimpleVertex { Id = GetId(1009) }))
                        .InV()
                        .AddE(new EmptyEdge { Id = GetId(1011) })
                        .To(first)))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_meta_properties() => _g
            .AddV(new RichVertex
            {
                Id = GetId(1012),
                PhoneNumbers =
                [
                    new VertexProperty<string>("+4912345")
                    {
                        Properties = new Dictionary<string, object>
                        {
                            { "MetaKey", "MetaValue" }
                        }
                    },
                    new VertexProperty<string>("+4923456")
                    {
                        Properties = new Dictionary<string, object>
                        {
                            { "MetaKey", 42 },
                            { "MetaProperty", 4711 }
                        }
                    }
                ]
            })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_overridden_name() => _g
            .ConfigureEnvironment(env => env
                .ConfigureModel(model => model
                    .ConfigureVertices(_ => _
                        .ConfigureElement<AbstractVertex>(__ => __
                            .ConfigureName(x => x.Name, "n")))))
            .AddV(new SiblingVertex { Id = GetId(1013), Name = "some name" })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_properties()
        {
            var from = new DateTime(2020, 4, 6, 14, 43, 36, DateTimeKind.Utc);
            var to = new DateTime(2020, 4, 8, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .AddV(new RichVertex
                {
                    Id = GetId(1014),
                    Name = "Alice",
                    Enum = SomeEnum.One,
                    PhoneNumbers =
                    [
                        new VertexProperty<string>("+4934567"),
                        new VertexProperty<string>("+4945678"),
                        new VertexProperty<string>("+4956789")
                    ]
                })
                .AddE(new RichEdge { Id = GetId(1016), From = from, To = to })
                .To(__ => __
                    .AddV(new RichVertex { Id = GetId(1015), Name = "Alice", Enum = SomeEnum.Two }))
                .SideEffect(__ => __
                    .AddV(new MetaPropertyVertex { Id = GetId(1017), Name = "+43", CountryCallingCode = "+43", Languages = ["de", "en"] }))
                .SideEffect(__ => __
                    .AddV(new MetaPropertyVertex { Id = GetId(1018), CountryCallingCode = "" }))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_types() => _g
            .AddV(new ScalarVertex { Id = GetId(1019), Enabled = true })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_with_user_supplied_ids_and_types_outside_model() => _g
            .ConfigureEnvironment(env => env
                .UseModel(GraphModel.FromBaseTypes<VertexWithStringId, EdgeWithStringId>()))
            .AddV(new VertexWithStringId { Id = Convert.ToString(GetId(1020), CultureInfo.InvariantCulture) })
            .Verify();

        [Fact]
        public virtual SettingsTask AddV_without_id() => _g
            .AddV(new SimpleVertex { IetfLanguageTag = "en" })
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Cap() => _g
            .V<RichVertex>()
            .Aggregate((__, aggregated) => __
                .Cap(aggregated))
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Cap_Select() => _g
            .V<RichVertex>()
            .Aggregate((__, aggregated) => __
                .Cap(aggregated)
                .Select(aggregated))
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Cap_Select_with_ints() => _g
            .V<RichVertex>()
            .CountLocal()
            .Aggregate((__, aggregated) => __
                .Cap(aggregated)
                .Select(aggregated))
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Cap_unfold() => _g
            .V<RichVertex>()
            .Aggregate((__, aggregated) => __
                .Cap(aggregated)
                .Unfold())
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Global() => _g
            .V<RichVertex>()
            .Aggregate((__, _) => __)
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Global_with_existing_step() => _g
            .V<RichVertex>()
            .Aggregate(new())
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_in_multi_subQuery_Select()
        {
            var stepLabel1 = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();
            var stepLabel2 = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .V<RichVertex>()
                .Coalesce(
                    __ => __
                        .Aggregate(stepLabel1),
                    __ => __
                        .Aggregate(stepLabel2))
                .Fold()
                .Select(stepLabel1, stepLabel2)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Aggregate_in_subQuery_Select()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .V<RichVertex>()
                .Map(__ => __
                    .Aggregate(stepLabel))
                .Fold()
                .Select(stepLabel)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Aggregate_Local() => _g
            .V<RichVertex>()
            .AggregateLocal((__, _) => __)
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Local_with_existing_step() => _g
            .V<RichVertex>()
            .AggregateLocal(new())
            .Verify();

        [Fact]
        public virtual SettingsTask Aggregate_Select()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .V<RichVertex>()
                .Aggregate(stepLabel)
                .Fold()
                .Select(stepLabel)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask And() => _g
            .V<RichVertex>()
            .And(
                __ => __
                    .InE<RichEdge>(),
                __ => __
                    .OutE<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask And_discard() => _g
            .V<RichVertex>()
            .And(
                __ => __.Discard())
            .Verify();

        [Fact]
        public virtual SettingsTask And_discard_with_sideEffect() => _g
            .V<RichVertex>()
            .And(
                __ => __
                    .Aggregate((__, _) => __
                        .Discard()),
                __ => __
                    .OutE())
            .Verify();

        [Fact]
        public virtual SettingsTask And_identity() => _g
            .V<RichVertex>()
            .And(
                __ => __)
            .Verify();

        [Fact]
        public virtual SettingsTask And_nested() => _g
            .V<RichVertex>()
            .And(
                __ => __
                    .OutE<PropertyEdge>(),
                __ => __
                    .And(
                        __ => __
                            .InE<RichEdge>(),
                        __ => __
                            .OutE<RichEdge>()))
            .Verify();

        [Fact]
        public virtual SettingsTask And_nested_or_optimization() => _g
            .V<RichVertex>()
            .And(
                __ => __.Or(
                    __ => __),
                __ => __.Out())
            .Verify();

        [Fact]
        public virtual SettingsTask And_optimization() => _g
            .V<RichVertex>()
            .And(
                __ => __,
                __ => __.Out())
            .Verify();

        [Fact]
        public virtual SettingsTask And_single() => _g
            .V<RichVertex>()
            .And(
                __ => __.Out())
            .Verify();

        [Fact]
        public virtual SettingsTask And_Values_Where1() => _g
            .V<RichVertex>()
            .And(__ => __
                .Values(x => x.Age)
                .Where(age => age > 36))
            .Verify();

        [Fact]
        public virtual SettingsTask And_Values_Where2() => _g
            .V<RichVertex>()
            .And(
                __ => __
                    .Values(x => x.Age)
                    .Where(age => age > 36),
                __ => __
                    .Values(x => x.Age)
                    .Where(age => age < 72))
            .Verify();

        [Fact]
        public virtual SettingsTask As_As_with_different_labels()
        {
            var label1 = "label1";
            var label2 = "label2";

            return _g
                .V<RichVertex>()
                .As(label1)
                .As(label2)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask As_followed_by_casted_Select() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .Out()
                .Select(stepLabel1.Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask As_followed_by_Select() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .Select(stepLabel1))
            .Verify();

        [Fact]
        public virtual SettingsTask As_idempotency_is_detected() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .As((__, stepLabel2) => __
                    .Select(stepLabel1, stepLabel2)))
            .Verify();

        [Fact]
        public virtual SettingsTask As_inlined_nested_Select() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .Out()
                .OfType<RichVertex>()
                .As((__, stepLabel2) => __
                    .Select(stepLabel1, stepLabel2)))
            .Verify();

        [Fact]
        public virtual SettingsTask As_inlined_nested_Select2() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .Out()
                .OfType<RichVertex>()
                .As((__, stepLabel2) => __
                    .Out()
                    .Select(stepLabel1, stepLabel2)))
            .Verify();

        [Fact]
        public virtual SettingsTask As_with_same_label()
        {
            var label = "label";

            return _g
                .V<RichVertex>()
                .As(label)
                .As(label)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask As_with_type_change()
        {
            IGremlinQueryBaseRec<RichVertex, IVertexGremlinQuery<RichVertex>> g = _g
                .V<RichVertex>();

            return g
                .As((_, stepLabel1) => _
                    .Label()
                    .Select(stepLabel1))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask AsDate_from_DateTimeOffset() => _g
            .Inject(DateTimeOffset.Parse("2023-08-02T00:00:00Z"))
            .AsDate()
            .Verify();

        [Fact]
        public virtual SettingsTask AsDate_from_long() => _g
            .Inject(1690934400000)
            .AsDate()
            .Verify();

        [Fact]
        public virtual SettingsTask AsDate_from_string() => _g
            .Inject("2023-08-02T00:00:00Z")
            .AsDate()
            .Verify();

        [Fact]
        public virtual SettingsTask AsString() => _g
            .Inject(42)
            .AsString()
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_one_case() => _g
            .Inject(3, 5)
            .Choose(_ => _
                .On(__ => __.Identity())
                .Case(3, __ => __.Constant(1)))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_only_default_case() => _g
            .V()
            .Where(__ => __.Properties())
            .Choose(_ => _
                .On(__ => __.Values())
                .Default(__ => __.Constant(1)))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate1() => _g
            .V()
            .Id()
            .Choose(
                x => x == (object)42,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate2() => _g
            .V()
            .Id()
            .Choose(
                x => x == (object)42,
                _ => _.Constant(true))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate3() => _g
            .V()
            .Id()
            .Cast<int>()
            .Choose(
                x => x < 42,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate4() => _g
            .V()
            .Id()
            .Cast<int>()
            .Choose(
                x => 42 > x,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate5() => _g
            .V()
            .Id()
            .Cast<int>()
            .Choose(
                x => 0 < x && x < 42,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate6() => _g
            .V()
            .Id()
            .Cast<int>()
            .Choose(
                x => 0 < x && x < 42 || x != 37,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate7() => _g
            .V()
            .Id()
            .Cast<int>()
            .Choose(
                x => 0 < x || x < 42 && x != 37,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Predicate8() => _g
            .V<Vertex>()
            .Choose(
                x => x.Id == (object)42,
                _ => _.Constant(true),
                _ => _.Constant(false))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Traversal1() => _g
            .V()
            .Choose(
                _ => _.Values(),
                _ => _.Out(),
                _ => _.In())
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_Traversal2() => _g
            .V()
            .Choose(
                _ => _.Values(),
                _ => _.Out())
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_two_cases() => _g
            .Inject(3, 4, 5)
            .Choose(_ => _
                .On(__ => __.Identity())
                .Case(3, __ => __.Constant(1))
                .Case(4, __ => __.Constant(2)))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_two_cases_default() => _g
            .V()
            .Where(__ => __.Properties())
            .Choose(_ => _
                .On(__ => __.Values())
                .Case(3, __ => __.Constant(1))
                .Case(4, __ => __.Constant(2))
                .Default(__ => __.Constant(3)))
            .Verify();

        [Fact]
        public virtual SettingsTask Choose_unproductive() => _g
            .V()
            .Choose(_ => _
                .On(__ => __.Values())
                .Case(3, __ => __.Constant(1)))
            .Verify()
            .ScrubVertexIds();

        [Fact]
        public virtual SettingsTask Coalesce() => _g
            .V()
            .Coalesce(
                _ => _
                    .Out())
            .Verify();

        [Fact]
        public virtual SettingsTask Coalesce_identity() => _g
            .V()
            .Coalesce(
                _ => _
                    .Identity())
            .Verify();

        [Fact]
        public virtual SettingsTask Coalesce_with_2_not_matching_subQueries() => _g
            .V()
            .Coalesce(
                _ => _.OutE(),
                _ => _.In())
            .Verify();

        [Fact]
        public virtual SettingsTask Coalesce_with_2_subQueries() => _g
            .V()
            .Coalesce(
                _ => _.Out(),
                _ => _.In())
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_strings() => _g
            .Inject(42)
            .AsString()
            .Concat("_1_", "_2_")
            .Concat("_3_")
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_strings_to_null() => _g
            .Inject<object>(42, null!, 43)
            .AsString()
            .Concat("a")
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_strings_with_extension() => _g
            .Inject("42")
            .Concat("_1_", "_2_")
            .Concat("_3_")
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_traversals() => _g
            .Inject(42)
            .AsString()
            .Concat(
                __ => __
                    .Constant("_a_"),
                __ => __
                    .Constant("_b_"))
            .Concat(__ => __
                .Constant("_c_"))
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_traversals_and_string() => _g
            .Inject(42)
            .AsString()
            .Concat(
                __ => __
                    .Constant("_a_"),
                __ => __
                    .Constant("_b_"))
            .Concat("_3_")
            .Verify();

        [Fact]
        public virtual SettingsTask Concat_traversals_with_extension() => _g
           .Inject("42")
           .Concat(
               __ => __
                   .Constant("_a_"),
               __ => __
                   .Constant("_b_"))
           .Concat(__ => __
               .Constant("_c_"))
           .Verify();

        [Fact]
        public virtual SettingsTask Constant() => _g
            .V()
            .Constant(42)
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_empty_array() => _g
            .V()
            .Constant(Array.Empty<object>())
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_empty_bool_array() => _g
            .V()
            .Constant(Array.Empty<bool>())
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_empty_string_array() => _g
            .V()
            .Constant(Array.Empty<string>())
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_null() => _g
            .V()
            .Constant<object?>(null)
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_single_bool_array() => _g
            .V()
            .Constant(new []{ true })
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_single_string_array() => _g
            .V()
            .Constant(new []{ "Hello"})
            .Verify();

        [Fact]
        public virtual SettingsTask Constant_string() => _g
            .V()
            .Constant("Hallo")
            .Verify();

        [Fact]
        public virtual async Task Contradicting_OfType() => _g
            .V()
            .OfType<RichVertex>()
            .Invoking(_ => _
                .OfType<MetaPropertyVertex>())
            .Should()
            .Throw<InvalidOperationException>();

        [Fact]
        public virtual SettingsTask Count() => _g
            .V()
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask CountGlobal() => _g
            .V()
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask CountLocal() => _g
            .V()
            .CountLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask CyclicPath() => _g
            .V()
            .Out()
            .Out()
            .CyclicPath()
            .Verify();

        [Fact]
        public virtual SettingsTask DateDiff_constant() => _g
            .Inject("2023-08-02T00:00:00Z")
            .AsDate()
            .Diff(DateTimeOffset.Parse("2023-08-03T00:00:00Z"))
            .Verify();

        [Fact]
        public virtual SettingsTask DateDiff_constant_through_extension() => _g
            .Inject(DateTimeOffset.Parse("2023-08-02T00:00:00Z"))
            .Diff(DateTimeOffset.Parse("2023-08-03T00:00:00Z"))
            .Verify();

        [Fact]
        public virtual SettingsTask DateDiff_traversal() => _g
            .Inject("2023-08-02T00:00:00Z")
            .AsDate()
            .Diff(__ => __
                .Constant("2023-08-03T00:00:00Z")
                .AsDate())
            .Verify();

        [Fact]
        public virtual SettingsTask DateDiff_traversal_through_extension() => _g
            .Inject(DateTimeOffset.Parse("2023-08-02T00:00:00Z"))
            .Diff(__ => __
                .Constant("2023-08-03T00:00:00Z")
                .AsDate())
            .Verify();

        [Fact]
        public virtual SettingsTask Dedup_Global() => _g
            .V()
            .Dedup()
            .Verify();

        [Fact]
        public virtual SettingsTask Dedup_Local() => _g
            .V()
            .Fold()
            .DedupLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask Discard() => _g
            .V<RichVertex>()
            .Discard()
            .Verify();

        [Fact]
        public virtual SettingsTask Discard_Discard() => _g
            .V<RichVertex>()
            .Discard()
            .Discard()
            .Verify();

        [Fact]
        public virtual SettingsTask E_baseType_Properties() => _g
            .E()
            .AsAdmin()
            .ChangeQueryType<IEdgeGremlinQueryBase>()
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask E_of_all_types1() => _g
            .E<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask E_of_all_types2() => _g
            .E()
            .Verify();

        [Fact]
        public virtual SettingsTask E_of_concrete_type() => _g
            .E<RichEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask E_Properties() => _g
            .E()
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask E_Properties_member() => _g
            .E<PropertyEdge>()
            .Properties(x => x.Since!)
            .Verify();

        [Fact]
        public virtual SettingsTask ElementMap() => _g
            .V<RichVertex>(GetId(10))
            .ElementMap()
            .Verify();

        [Fact]
        public virtual SettingsTask ElementMap_Cast() => _g
            .V<RichVertex>(GetId(10))
            .ElementMap()
            .Cast<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask Emit_Repeat() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Emit()
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Emit_Repeat_Times() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Emit()
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Times(10))
            .Verify();

        [Fact]
        public virtual SettingsTask Emit_Repeat_Until() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Emit()
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Explicit_As()
        {
            var stepLabel = new StepLabel<RichVertex>();

            return _g
                .V<RichVertex>()
                .As(stepLabel)
                .Select(stepLabel)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Explicit_As_with_string() => _g
            .V<RichVertex>()
            .As("stepLabel")
            .Select<RichVertex>("stepLabel")
            .Verify();

        [Fact]
        public virtual SettingsTask Fail_with_message() => _g
            .V<object>()
            .Fail("There's been an error.")
            .Verify();

        [Fact]
        public virtual SettingsTask Fail_without_message() => _g
            .V<object>()
            .Fail()
            .Verify();

        [Fact]
        public virtual SettingsTask FlatMap() => _g
            .V<RichVertex>()
            .FlatMap(__ => __.Out<RichEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Fold() => _g
            .V()
            .Fold()
            .Verify();

        [Fact]
        public virtual SettingsTask Fold_Fold_Unfold_Unfold() => _g
            .V()
            .Fold()
            .Fold()
            .Unfold()
            .Unfold()
            .Verify();

        [Fact]
        public virtual SettingsTask Fold_SideEffect() => _g
            .V()
            .Fold()
            .SideEffect(x => x.Identity())
            .Unfold()
            .Verify();

        [Fact]
        public virtual SettingsTask Fold_Unfold() => _g
            .V()
            .Fold()
            .Unfold()
            .Verify();

        [Fact]
        public virtual SettingsTask Format1() => _g
            .V<RichVertex>()
            .Order(_ => _
                .By(x => x.Name))
            .As((__, _) => __
                .Format(x => $"_{x}_"))
            .Verify();

        [Fact]
        public virtual SettingsTask Format2() => _g
            .V<RichVertex>()
            .Order(_ => _
                .By(x => x.Name))
            .As((__, _) => __
                .Format(x => $"_{x}_{x.Name}_"))
            .Verify();

        [Fact]
        public virtual SettingsTask Format3() => _g
            .V<RichVertex>()
            .Order(_ => _
                .By(x => x.Name))
            .As((__, p) => __
                .Format(x => $"_{x}_{x.Name}_{p}_"))
            .Verify();

        [Fact]
        public virtual SettingsTask Format4() => _g
            .V<RichVertex>()
            .Order(_ => _
                .By(x => x.Name))
            .As((__, p) => __
                .Format(x => $"_{x}_{x.Name}_{p}_{x.Age}_"))
            .Verify();

        [Fact]
        public virtual SettingsTask Format5() => _g
           .V<RichVertex>()
           .Order(_ => _
               .By(x => x.Name))
           .As((__, p) => __
               .Format(x => $"_{x}_{x.Name}_{p}_{x.Age}_{42}"))
           .Verify();

        [Fact]
        public virtual SettingsTask Group() => _g
            .V<RichVertex>()
            .Group()
            .Verify();

        [Fact]
        public virtual SettingsTask Group_with_key() => _g
            .V()
            .Group(_ => _
                .ByKey(_ => _.Label()))
            .Verify();

        [Fact]
        public virtual SettingsTask Group_with_key_and_value1() => _g
            .V<RichVertex>()
            .Group(_ => _
                .ByKey(_ => _
                    .Label())
                .ByValue(_ => _
                    .Out<PropertyEdge>()
                    .OfType<MetaPropertyVertex>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Group_with_key_and_value2() => _g
            .V()
            .Order(b => b
                .By(__ => __.Id()))
            .Group(_ => _
                .ByKey(_ => _.Label())
                .ByValue(_ => _
                    .Values()
                    .Fold()))
            .Verify();

        [Fact]
        public virtual SettingsTask Group_with_key_identity() => _g
            .V<Vertex>()
            .Group(_ => _
                .ByKey(_ => _))
            .Verify();

        [Fact]
        public virtual SettingsTask Group_with_key_select() => _g
            .V()
            .Group(_ => _
                .ByKey(__ => __.Label()))
            .Select(x => x["RichVertex"])
            .CountLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask Identity() => _g
            .V<RichVertex>()
            .Identity()
            .Verify();

        [Fact]
        public virtual SettingsTask Identity_Identity() => _g
            .V<RichVertex>()
            .Identity()
            .Identity()
            .Verify();

        [Fact]
        public virtual SettingsTask In() => _g
            .V<RichVertex>()
            .In<RichEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask In_2() => _g
            .V<RichVertex>()
            .In<RichEdge, PropertyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask In_3() => _g
            .V<RichVertex>()
            .In<RichEdge, PropertyEdge, EmptyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask In_of_all_types_max() => _g
            .V()
            .In<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask In_of_all_types_min() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(o => o
                    .SetValue(GremlinqOption.FilterLabelsVerbosity, FilterLabelsVerbosity.Minimum)))
            .V()
            .In<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask InE() => _g
            .V<RichVertex>()
            .InE<RichEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask InE_2() => _g
            .V<RichVertex>()
            .InE<RichEdge, PropertyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask InE_3() => _g
            .V<RichVertex>()
            .InE<RichEdge, PropertyEdge, EmptyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask InE_of_all_types_max() => _g
            .V()
            .InE<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask InE_of_all_types_min() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(x => x
                    .SetValue(GremlinqOption.FilterLabelsVerbosity, FilterLabelsVerbosity.Minimum)))
            .V()
            .InE<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask Inject() => _g
            .Inject(36, 37, 38)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Coin() => _g
            .Inject(42)
            .Coin(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_LimitLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .LimitLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_LimitLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .LimitLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_LimitLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .LimitLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_RangeLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .RangeLocal(0, 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_RangeLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .RangeLocal(0, 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_RangeLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .RangeLocal(0, 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_TailLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .TailLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_TailLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .TailLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit0_Fold_TailLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(0)
            .Fold()
            .TailLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_LimitLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .LimitLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_LimitLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .LimitLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_LimitLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .LimitLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_RangeLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .RangeLocal(0, 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_RangeLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .RangeLocal(0, 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_RangeLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .RangeLocal(0, 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_TailLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .TailLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_TailLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .TailLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit1_Fold_TailLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Fold()
            .TailLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_LimitLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .LimitLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_LimitLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .LimitLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_LimitLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .LimitLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_RangeLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .RangeLocal(0, 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_RangeLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .RangeLocal(0, 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_RangeLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .RangeLocal(0, 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_TailLocal_0() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .TailLocal(0)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_TailLocal_1() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .TailLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Inject_Limit2_Fold_TailLocal_2() => _g
            .Inject(42, 43, 44)
            .Limit(2)
            .Fold()
            .TailLocal(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Label() => _g
            .V()
            .Label()
            .Verify();

        [Fact]
        public virtual SettingsTask Length() => _g
            .Inject("aBcDeFg")
            .AsString()
            .Length()
            .Verify();

        [Fact]
        public virtual SettingsTask Length_with_extension() => _g
            .Inject("aBcDeFg")
            .Length()
            .Verify();

        [Fact]
        public virtual SettingsTask LimitGlobal() => _g
            .Inject(42, 43, 44)
            .Limit(1)
            .Verify();

        [Fact]
        public virtual SettingsTask LimitLocal() => _g
            .Inject(42, 43)
            .Fold()
            .LimitLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask Local_identity() => _g
            .V()
            .Local(__ => __)
            .Verify();

        [Fact]
        public virtual SettingsTask Map() => _g
            .V<RichVertex>()
            .Map(__ => __.Out<RichEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Map_Identity() => _g
            .V<RichVertex>()
            .Map(__ => __)
            .Verify();

        [Fact]
        public virtual SettingsTask Map_Select_operation() => _g
            .V<RichVertex>()
            .As((_, stepLabel1) => _
                .As((__, stepLabel2) => __
                    .Map(__ => __
                        .Select(stepLabel1, stepLabel2))))
            .Verify();

        [Fact]
        public virtual SettingsTask MaxGlobal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Max()
            .Verify();

        [Fact]
        public virtual SettingsTask MaxLocal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Fold()
            .MaxLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask MeanGlobal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Mean()
            .Verify();

        [Fact]
        public virtual SettingsTask MeanLocal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Fold()
            .MeanLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask MinGlobal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Min()
            .Verify();

        [Fact]
        public virtual SettingsTask MinLocal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Fold()
            .MinLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask Multi_Inject_V() => _g
            .Inject(36, 37, 38)
            .V<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask Multi_step_serialization() => _g
            .ConfigureEnvironment(env => env
                .ConfigureSerializer(ser => ser
                    .Add(Create<EStep, Step[]>((_, env, _, recurse) => recurse
                        .TransformTo<Step[]>()
                        .From(
                            new Step[]
                            {
                                new VStep(ImmutableArray<object>.Empty),
                                new OutEStep(ImmutableArray<string>.Empty)
                            },
                            env)))))
            .E()
            .Verify();

        [Fact]
        public virtual SettingsTask Multi_step_serialization_with_forgotten_serialize() => _g
            .ConfigureEnvironment(env => env
                .ConfigureSerializer(ser => ser
                    .Add(Create<EStep, Step[]>((_, _, _, _) =>
                    [
                        new VStep(ImmutableArray<object>.Empty),
                        new OutEStep(ImmutableArray<string>.Empty)
                    ]))))
            .E()
            .Verify();

        [Fact]
        public virtual SettingsTask Nested_contradicting_Select_operations_does_not_throw() => _g
            .V<RichVertex>()
            .As((__, stepLabel1) => __
                .As((__, stepLabel2) => __
                    .Select(stepLabel1, stepLabel2)
                    .As((__, tuple) => __
                        .Select(tuple, stepLabel1))))
            .Verify();

        [Fact]
        public virtual SettingsTask Nested_Select_operations() => _g
            .V<RichVertex>()
            .As((__, stepLabel1) => __
                .As((__, stepLabel2) => __
                    .Select(stepLabel1, stepLabel2)
                    .As((__, tuple) => __
                        .Select(stepLabel1, tuple))))
            .Verify();

        [Fact]
        public virtual SettingsTask Not1() => _g
            .V()
            .Not(__ => __.Out<RichEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Not2() => _g
            .V()
            .Not(__ => __.OfType<SimpleVertex>())
            .Verify();

        [Fact]
        public virtual SettingsTask Not3() => _g
            .V()
            .Not(__ => __.OfType<AbstractVertex>())
            .Verify();

        [Fact]
        public virtual SettingsTask OfType_abstract() => _g
            .V()
            .OfType<AbstractVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask OfType_redundant1() => _g
            .V()
            .OfType<SiblingVertex>()
            .OfType<AbstractVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask OfType_redundant2() => _g
            .V()
            .OfType<SiblingVertex>()
            .OfType<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask OfType_redundant3() => _g
            .V()
            .OfType<SiblingVertex>()
            .Cast<object>()
            .OfType<AbstractVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask OfType_redundant4() => _g
            .V()
            .OfType<AbstractVertex>()
            .OfType<SiblingVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask Optional() => _g
            .V()
            .Optional(
                __ => __.Out<RichEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Or() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .InE<RichEdge>(),
                __ => __
                    .OutE<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Or_discard() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .OutE()
                    .Discard(),
                __ => __
                    .OutE())
            .Verify();

        [Fact]
        public virtual SettingsTask Or_discard_with_predicate() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .Discard(),
                __ => __
                    .Where(x => x.Age > 36))
            .Verify();

        [Fact]
        public virtual SettingsTask Or_discard_with_sideEffect() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .Aggregate((__, _) => __
                        .Discard()),
                __ => __
                    .OutE())
            .Verify();

        [Fact]
        public virtual SettingsTask Or_identity() => _g
            .V<RichVertex>()
            .Or(
                __ => __,
                __ => __
                    .OutE<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Or_nested() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .OutE<PropertyEdge>(),
                __ => __
                    .Or(
                        __ => __
                            .InE<RichEdge>(),
                        __ => __
                            .OutE<RichEdge>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Or_nested_and_optimization() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .OutE<PropertyEdge>(),
                __ => __
                    .And(
                        __ => __,
                        __ => __))
            .Verify();

        [Fact]
        public virtual SettingsTask Or_two_step_traversal() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .Out<PropertyEdge>(),
                __ => __
                    .OutE<PropertyEdge>()
                    .InV())
            .Verify();

        [Fact]
        public virtual SettingsTask Or_Values_Where1() => _g
            .V<RichVertex>()
            .Or(__ => __
                .Values(x => x.Age)
                .Where(age => age > 36))
            .Verify();

        [Fact]
        public virtual SettingsTask Or_Values_Where2() => _g
            .V<RichVertex>()
            .Or(
                __ => __
                    .Values(x => x.Age)
                    .Where(age => age > 36),
                __ => __
                    .Values(x => x.Age)
                    .Where(age => age < 72))
            .Verify();

        [Fact]
        public virtual SettingsTask Order_Fold_Unfold() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Order(b => b
                .By(x => x.Name))
            .Fold()
            .Unfold()
            .Verify();

        [Fact]
        public virtual SettingsTask Order_scalars() => _g
            .V<RichVertex>()
            .Local(__ => __.Count())
            .Order(b => b
                .By(__ => __))
            .Verify();

        [Fact]
        public virtual SettingsTask Order_scalars_local() => _g
            .V<RichVertex>()
            .Local(__ => __.Count())
            .OrderLocal(b => b
                .By(__ => __))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_member() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Order(b => b
                .By(x => x.Name))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_member_ThenBy_member() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Where(x => x
                .Values(y => y.Age))
            .Order(b => b
                .By(x => x.Name)
                .By(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_ThenByDescending_member() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Where(x => x.Values(y => y.Age))
            .Order(b => b
                .By(x => x.Name)
                .ByDescending(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_ThenByDescending_traversal() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Where(x => x.Values(y => y.Enum!))
            .Order(b => b
                .By(__ => __.Values(x => x.Name!))
                .ByDescending(__ => __.Enum))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_traversal() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Order(b => b
                .By(__ => __.Values(x => x.Name!)))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_traversal_ThenBy() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Where(x => x.Values(y => y.Enum!))
            .Order(b => b
                .By(__ => __.Values(x => x.Name!))
                .By(__ => __.Enum))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderBy_traversal_ThenBy_traversal() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Where(x => x.Values(y => y.Enum!))
            .Order(b => b
                .By(__ => __.Values(x => x.Name!))
                .By(__ => __.Values(x => x.Enum!)))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderByDescending_member() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Order(b => b
                .ByDescending(x => x.Name))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderByDescending_traversal() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .Order(b => b
                .ByDescending(__ => __.Values(x => x.Name!)))
            .Verify();

        [Fact]
        public virtual SettingsTask OrderLocal_by_member() => _g
            .V<RichVertex>()
            .Where(x => x.Name != null)
            .OrderLocal(b => b
                .By(x => x.Name))
            .Verify();

        [Fact]
        public virtual SettingsTask Out() => _g
            .V<RichVertex>()
            .Out<RichEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask Out_2() => _g
            .V<RichVertex>()
            .Out<RichEdge, PropertyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask Out_3() => _g
            .V<RichVertex>()
            .Out<RichEdge, PropertyEdge, EmptyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask Out_does_not_include_abstract_edge() => _g
            .V<RichVertex>()
            .Out<Edge>()
            .Verify();

        [Fact]
        public virtual SettingsTask Out_of_all_types_max() => _g
            .V()
            .Out<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask Out_of_all_types_min() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(o => o
                    .SetValue(GremlinqOption.FilterLabelsVerbosity, FilterLabelsVerbosity.Minimum)))
            .V()
            .Out<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask OutE() => _g
            .V<RichVertex>()
            .OutE<RichEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask OutE_2() => _g
            .V<RichVertex>()
            .OutE<RichEdge, PropertyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask OutE_3() => _g
            .V<RichVertex>()
            .OutE<RichEdge, PropertyEdge, EmptyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask OutE_of_all_types_max() => _g
            .V()
            .OutE<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask OutE_of_all_types_min() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(o => o
                    .SetValue(GremlinqOption.FilterLabelsVerbosity, FilterLabelsVerbosity.Minimum)))
            .V()
            .OutE<object>()
            .Verify();

        [Fact]
        public virtual SettingsTask Path() => _g
            .V()
            .Out()
            .Out()
            .Path()
            .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage10() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage11() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage12() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage13() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage14() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage15() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage2() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage3() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage4() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage5() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage6() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage7() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage8() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_for_coverage9() => _g
           .V<MetaPropertyVertex>()
           .Where(x => x.CountryCallingCode != null)
           .Project(__ => __
               .ToTuple()
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode)
               .By(x => x.CountryCallingCode))
           .Verify();

        [Fact]
        public virtual SettingsTask Project_to_property_with_builder() => _g
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(_ => _
                .ToDynamic()
                .By("item1!", __ => __.Constant("item1"))
                .By(x => x.Id!))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_tuple_maximum_expressions() => _g
            .V<MetaPropertyVertex>()
            .Where(x => x.CountryCallingCode != null)
            .Project(__ => __
                .ToTuple()
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode)
                .By(x => x.CountryCallingCode))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type() => _g
            .Inject(42)
            .Project(_ => _
                .To<ProjectRecord>()
                .By(x => x.In, __ => __.Constant("in_value"))
                .By(x => x.Out, __ => __.Constant("out_value"))
                .By(x => x.Count, __ => __.Constant("count_value"))
                .By(x => x.Properties, __ => __.Constant("properties_value")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type_from_empty_traversal() => _g
            .Inject(42)
            .Limit(0)
            .Project(_ => _
                .To<ProjectRecordStruct>()
                .By(x => x.In, __ => __.Identity())
                .By(x => x.Out, __ => __.Identity())
                .By(x => x.Count, __ => __.Identity())
                .By(x => x.Properties, __ => __.Identity()))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type_with_identity() => _g
            .Inject(42)
            .Project(_ => _
                .To<ProjectRecordStruct>()
                .By(x => x.In, __ => __.Identity())
                .By(x => x.Out, __ => __.Identity())
                .By(x => x.Count, __ => __.Identity())
                .By(x => x.Properties, __ => __.Identity()))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type_with_select() => _g
            .Inject(42)
            .Project(_ => _
                .To<ProjectRecord>()
                .By(x => x.In, __ => __.Constant("in_value"))
                .By(x => x.Out, __ => __.Constant("out_value"))
                .By(x => x.Count, __ => __.Constant("count_value"))
                .By(x => x.Properties, __ => __.Constant("properties_value")))
            .Select(x => x.In, x => x.Out)
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type_with_struct() => _g
            .Inject(42)
            .Project(_ => _
                .To<ProjectRecordStruct>()
                .By(x => x.In, __ => __.Constant("in_value"))
                .By(x => x.Out, __ => __.Constant("out_value"))
                .By(x => x.Count, __ => __.Constant("count_value"))
                .By(x => x.Properties, __ => __.Constant("properties_value")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_to_type_without_explicit_identity() => _g
            .Inject(42)
            .Project(_ => _
                .To<ProjectRecordStruct>()
                .By(x => x.In, __ => __)
                .By(x => x.Out, __ => __)
                .By(x => x.Count, __ => __)
                .By(x => x.Properties, __ => __))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_builder_1() => _g
            .Inject(42)
            .Project(_ => _
                .ToDynamic()
                .By("item1!", __ => __.Constant("item1")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_builder_4() => _g
            .Inject(42)
            .Project(_ => _
                .ToDynamic()
                .By("item1!", __ => __.Constant("item1"))
                .By("item2!", __ => __.Constant("item2"))
                .By("item3!", __ => __.Constant("item3"))
                .By("item4!", __ => __.Constant("item4")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_cast() => _g
            .Inject(42)
            .Project(_ => _
                .ToDynamic()
                .By("in", __ => __.Constant("in_value"))
                .By("out", __ => __.Constant("out_value"))
                .By("count", __ => __.Constant("count_value"))
                .By("properties", __ => __.Constant("properties_value")))
            .Cast<ProjectRecord>()
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_identity() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __)
                .By(__ => __.Constant("item2")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_local() => _g
            .Inject(42)
            .Project(__ => __
                .ToDynamic()
                .By("name", __ => __)
                .By(__ => __
                    .Local(__ => __
                        .Constant("item2"))))
            .Verify();

        [Fact]
        public virtual SettingsTask Project_with_named_identity() => _g
            .Inject(42)
            .Project(__ => __
                .ToDynamic()
                .By("name", __ => __)
                .By(__ => __.Constant("item2")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project2() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project2_guarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Discard()))
            .Verify();

        [Fact]
        public virtual SettingsTask Project2_Where() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Fold()))
            .Where(x => x.Item2.Length == 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Project2_Where_lower() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Fold()))
            .Where(x => x.Item2.Length < 3)
            .Cast<(string A, object[] B)>()
            .Verify();

        [Fact]
        public virtual SettingsTask Project2_with_Property() => _g
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Id!))
            .Verify();

        [Fact]
        public virtual SettingsTask Project2_with_Property_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Id!))
            .Verify();

        [Fact]
        public virtual SettingsTask Project3() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_Select1() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3")))
            .Select(x => x.Item1)
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_Select1_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3")))
            .Select(x => x.Item1)
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_Select2() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3")))
            .Select(
                x => x.Item1,
                x => x.Item2)
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_Select2_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Discard()))
            .Select(
                x => x.Item1,
                x => x.Item2)
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Discard()))
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_with_Property() => _g
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Label))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Label!))
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_with_Property_Select2() => _g
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Id!))
            .Select(
                x => x.Item1,
                x => x.Item3)
            .Verify();

        [Fact]
        public virtual SettingsTask Project3_with_Property_Select2_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Id!))
            .Select(
                x => x.Item1,
                x => x.Item3)
            .Verify();

        [Fact]
        public virtual SettingsTask Project4() => _g
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3"))
                .By(__ => __.Constant("item4")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project4_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .Inject(42)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(__ => __.Constant("item3"))
                .By(__ => __.Discard()))
            .Verify();

        [Fact]
        public virtual SettingsTask Project4_with_Property() => _g
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(x => x.Id!)
                .By(__ => __.Constant("item4")))
            .Verify();

        [Fact]
        public virtual SettingsTask Project4_with_Property_unguarded() => _g
            .ConfigureEnvironment(_ => _
                .ConfigureOptions(o => o.SetValue(GremlinqOption.EnableEmptyProjectionValueProtection, true)))
            .V<RichVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Project(__ => __
                .ToTuple()
                .By(__ => __.Constant("item1"))
                .By(__ => __.Constant("item2"))
                .By(x => x.Id!)
                .By(__ => __.Constant("item4")))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Meta() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Meta<MetaModel>()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Meta_ValueMap() => _g
            .V()
            .Properties()
            .Meta<MetaModel>()
            .ValueMap()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Meta_Values() => _g
            .V()
            .Properties()
            .Meta<MetaModel>()
            .Values()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Meta_Values_Projected() => _g
            .V()
            .Properties()
            .Meta<MetaModel>()
            .Values(x => x.ValidFrom)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Meta_Where1() => _g
            .V<SiblingVertex>()
            .Properties()
            .Meta<MetaModel>()
            .Where(x => x.Properties!.ValidFrom >= new DateTimeOffset(2019, 01, 01, 01, 00, 00, TimeSpan.Zero))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_of_member() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_of_three_members() => _g
            .V<MetaPropertyVertex>()
            .Properties(
                x => x.Name!,
                x => x.CountryCallingCode!,
                x => x.Languages!)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_of_two_members1() => _g
            .V<MetaPropertyVertex>()
            .Properties(
                x => x.Name!,
                x => x.CountryCallingCode!)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_of_two_members2() => _g
            .V<MetaPropertyVertex>()
            .Properties(
                x => x.Name!,
                x => x.Languages!)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties_as_select() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Properties()
            .As((__, s) => __
                .Select(s))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties_key() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Properties()
            .Key()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties_Value() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Properties()
            .Value()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties_Where_key() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Properties()
            .Where(x => x.Key == "ValidFrom")
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties_Where_key_equals_stepLabel() => _g
            .Inject("ValidFrom")
            .As((__, stepLabel) => __
                .V<SiblingVertex>()
                .Properties(x => x.Locations!)
                .Properties()
                .Where(x => x.Key == stepLabel.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties1() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Properties2() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_typed_no_parameters() => _g
            .V()
            .Properties<string>()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_ValueMap_typed() => _g
            .V()
            .Properties()
            .ValueMap<string>()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_ValueMap_untyped() => _g
            .V()
            .Properties()
            .ValueMap()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values_Id() => _g
            .V()
            .Properties()
            .Values(x => x.Id)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values_Id_Label() => _g
            .V()
            .Properties()
            .Values(
                x => x.Label,
                x => x.Id)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values_Label() => _g
            .V()
            .Properties()
            .Values(x => x.Label)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values_typed() => _g
            .V()
            .Properties()
            .Values<string>()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values_untyped() => _g
            .V()
            .Properties()
            .Values()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Values2() => _g
            .V()
            .Properties()
            .Values<int>("MetaProperty")
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Dictionary_key1() => _g
            .V<RichVertex>()
            .Properties()
#pragma warning disable 252,253
            .Where(x => x.Properties!["MetaKey"] == "MetaValue")
#pragma warning restore 252,253
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Dictionary_key2() => _g
            .V<RichVertex>()
            .Properties()
            .Where(x => (int)x.Properties!["MetaKey"] < 100)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Id() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
#pragma warning disable 252,253
            .Where(x => x.Id == "id")
#pragma warning restore 252,253
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Id_equals_static_field() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
#pragma warning disable 252,253
            .Where(x => x.Id == Id)
#pragma warning restore 252,253
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Label_2() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
            .Where(x => x.Label == "Languages")
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Label_equals_StepLabel() => _g
            .Inject("Languages")
            .As((__, l) => __
                .V<MetaPropertyVertex>()
                .Properties(x => x.Languages!)
                .Where(x => x.Label == l.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Meta_key() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Where(x => x.Properties!.ValidFrom == new DateTimeOffset(2019, 01, 01, 01, 00, 00, TimeSpan.Zero))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_Meta_key_reversed() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Where(x => new DateTimeOffset(2019, 01, 01, 01, 00, 00, TimeSpan.Zero) == x.Properties!.ValidFrom)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_neq_Label() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
            .Where(x => x.Label != "label")
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_neq_Label_workaround() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
            .Where(x => x
                .Label()
                .Where(l => l != "label"))
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where_reversed() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
            .Where(x => "de" == x.Value)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where1() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Languages!)
            .Where(x => x.Value == "de")
            .Verify();

        [Fact]
        public virtual SettingsTask Properties_Where2() => _g
            .V<RichVertex>()
            .Properties()
            .Where(x => x.Label == "Age")
            .Where(x => (int)x.Value < 10)
            .Verify();

        [Fact]
        public virtual SettingsTask Properties1() => _g
            .V()
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask Properties2() => _g
            .E()
            .Properties()
            .Verify();

        [Fact]
        public virtual SettingsTask Property_Guid_value()
        {
            var guid = Guid.Parse("{AEBACDFB-2C00-4808-A8B6-8D62217A8059}");

            return _g
                .V<RichVertex>()
                .Property("GuidKey", guid)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Property_list() => _g
            .V<SiblingVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Property(x => x.PhoneNumbers!, "+4912345")
            .Verify();

        [Fact]
        public virtual SettingsTask Property_null() => _g
            .V<SiblingVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Limit(1)
            .Property(x => x.PhoneNumbers!, null!)
            .Verify();

        [Fact]
        public virtual SettingsTask Property_single() => _g
            .V<RichVertex>()
            .Property(x => x.Age, 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Property_single_from_stepLabel() => _g
            .Inject(36)
            .As((__, age) => __
                .V<RichVertex>()
                .Property(x => x.Age, age))
            .Verify();

        [Fact]
        public virtual SettingsTask Property_single_traversal() => _g
            .V<RichVertex>()
            .Property(
                x => x.Age,
                __ => __
                    .Values(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Property_single_with_dictionary_meta1() => _g
            .V<MetaPropertyVertex>()
            .Order(b => b
                .By(x => x.Id))
            .Property(x => x.LocalizableDescription, new VertexProperty<object, IDictionary<string, string>>("")
            {
                Properties = new Dictionary<string, string>
                {
                    { "someKey", "value" }
                }
            })
            .Verify();

        [Fact]
        public virtual SettingsTask Property_single_with_meta() => _g
            .V<RichVertex>()
            .Property(x => x.Age, new VertexProperty<int>(36)
            {
                Properties = new Dictionary<string, object>
                {
                    { "Meta", "value" }
                }
            })
            .Verify();

        [Fact]
        public virtual SettingsTask Property_stringKey() => _g
            .V<RichVertex>()
            .Property("StringKey1", 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Property_stringKey_traversal() => _g
            .V<RichVertex>()
            .Property(
                "StringKey2",
                __ => __.Constant(36))
            .Verify();

        [Fact]
        public virtual SettingsTask RangeGlobal() => _g
            .Inject(42, 43, 44)
            .Range(1, 3)
            .Verify();

        [Fact]
        public virtual SettingsTask RangeLocal() => _g
            .Inject(42, 43)
            .Fold()
            .RangeLocal(1, 3)
            .Verify();

        [Fact]
        public virtual SettingsTask Repeat_Emit() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Emit())
            .Verify();

        [Fact]
        public virtual SettingsTask Repeat_Emit_Times() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Emit()
                .Times(10))
            .Verify();

        [Fact]
        public virtual SettingsTask Repeat_Emit_Until() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Emit()
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Repeat_Out() => _g
            .V<RichVertex>()
            .Loop(_ => _
                .Repeat(__ => __
                    .Out<RichEdge>()
                    .OfType<RichVertex>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Repeat_Times() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Times(2))
            .Verify();

        [Fact]
        public virtual SettingsTask RepeatUntil() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask RepeatUntil_false()
        {
            var empty = Array.Empty<int>();

            return _g
                .V<RichVertex>()
                .Loop(_ => _
                    .Repeat(__ => __
                        .InE()
                        .OutV<RichVertex>())
                    .Until(__ => __
                        .Where(x => empty.Contains(x.Age))))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask RepeatUntil_true() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Until(__ => __))
            .Verify();

        [Fact]
        public virtual SettingsTask Replace() => _g
            .Inject("abcdef")
            .AsString()
            .Replace("bc", "xy")
            .Verify();

        [Fact]
        public virtual SettingsTask Replace_non_existing() => _g
            .Inject("abcdef")
            .AsString()
            .Replace("bd", "xy")
            .Verify();

        [Fact]
        public virtual SettingsTask Replace_non_existing_with_extension() => _g
            .Inject("abcdef")
            .Replace("bd", "xy")
            .Verify();

        [Fact]
        public virtual SettingsTask Replace_with_extension() => _g
            .Inject("abcdef")
            .Replace("bc", "xy")
            .Verify();

        [Fact]
        public virtual SettingsTask ReplaceE()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            var worksFor = new RichEdge { Id = GetId(1002), From = now, To = now, Role = "Admin" };

            return _g
                .ReplaceE(worksFor)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask ReplaceE_With_Config()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);
            var worksFor = new RichEdge { Id = GetId(1002), From = now, To = now, Role = "Admin" };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureEdges(_ => _
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreOnUpdate(p => p.Id)))))
                .ReplaceE(worksFor)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask ReplaceV()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Id = GetId(1000), Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ReplaceV(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask ReplaceV_With_Config()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Id = GetId(1000), Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreOnUpdate(p => p.RegistrationDate)))))
                .ReplaceV(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Reverse() => _g
            .Inject("abcdef")
            .AsString()
            .Reverse()
            .Verify();

        [Fact]
        public virtual SettingsTask Reverse_with_extension() => _g
            .Inject("abcdef")
            .Reverse()
            .Verify();

        [Fact]
        public virtual SettingsTask Set_Meta_Property_to_null() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Property("metaKey", default(object))
            .Verify();

        [Fact]
        public virtual SettingsTask Set_Meta_Property1() => _g
            .V<MetaPropertyVertex>()
            .Properties(x => x.Name!)
            .Property("metaKey", 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Set_Meta_Property2()
        {
            var d = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);

            return _g
                .V<RichVertex>()
                .Properties(x => x.Name!)
                .Property(x => x.ValidFrom, d)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask SideEffect_explicit_identity() => _g
            .Inject(42)
            .SideEffect(__ => __
                .Identity())
            .Verify();

        [Fact]
        public virtual SettingsTask SideEffect_identity() => _g
            .Inject(42)
            .SideEffect(__ => __)
            .Verify();

        [Fact]
        public virtual SettingsTask SideEffect_Identity_identity() => _g
            .Inject(42)
            .SideEffect(__ => __
                .Identity())
            .Verify();

        [Fact]
        public virtual SettingsTask SideEffect_SideEffect_Identity() => _g
            .Inject(42)
            .SideEffect(__ => __
                .SideEffect(__ => __
                    .Identity()))
            .Verify();

        [Fact]
        public virtual SettingsTask SimplePath() => _g
            .V()
            .Out()
            .Out()
            .SimplePath()
            .Verify();

        [Fact]
        public virtual SettingsTask Single_Inject_V() => _g
            .Inject(42)
            .V()
            .Verify();

        [Fact]
        public virtual SettingsTask SkipGlobal() => _g
            .Inject(42, 43, 44)
            .Skip(1)
            .Verify();

        [Fact]
        public virtual SettingsTask SkipLocal() => _g
            .Inject(42, 43)
            .Fold()
            .SkipLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_Aggregate_contains_vertex() => _g
            .V<RichVertex>()
            .Limit(1)
            .Aggregate((__, aggregated) => __
                .V<RichVertex>()
                .Where(person => aggregated.Value.Contains(person)))
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_Aggregate_does_not_contain_vertex() => _g
            .V<RichVertex>()
            .Limit(1)
            .Aggregate((__, aggregated) => __
                .V<RichVertex>()
                .Where(person => !aggregated.Value.Contains(person)))
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_Aggregate_in_SideEffect_contains_vertex()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .Inject(0)
                .SideEffect(__ => __
                    .V<RichVertex>()
                    .Limit(1)
                    .Aggregate(stepLabel))
                .V<RichVertex>()
                .Where(person => stepLabel.Value.Contains(person))
                .Count()
                .Verify();
        }

        [Fact]
        public virtual SettingsTask StepLabel_of_Aggregate_in_SideEffect_does_not_contain_vertex()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .Inject(0)
                .SideEffect(__ => __
                    .V<RichVertex>()
                    .Limit(1)
                    .Aggregate(stepLabel))
                .V<RichVertex>()
                .Where(person => !stepLabel.Value.Contains(person))
                .Count()
                .Verify();
        }

        [Fact]
        public virtual SettingsTask StepLabel_of_array_contains_element() => _g
            .Inject(36, 37, 38)
            .Fold()
            .As((_, ints) => _
                .V<RichVertex>()
                .Where(person => ints.Value.Contains(person.Age)))
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_array_contains_element_graphson() => _g
            .Inject(36, 37, 38)
            .Fold()
            .As((_, ints) => _
                .V<RichVertex>()
                .Where(person => ints.Value.Contains(person.Age)))
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_array_contains_vertex() => _g
            .V()
            .Fold()
            .As((_, v) => _
                .V<RichVertex>()
                .Where(person => v.Value.Contains(person)))
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_array_does_not_contain_vertex() => _g
            .V()
            .Fold()
            .As((_, v) => _
                .V<RichVertex>()
                .Where(person => !v.Value.Contains(person)))
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_object_array_contains_element() => _g
            .Inject(36, 37, 38)
            .Cast<object>()
            .Fold()
            .As((_, ints) => _
                .V<RichVertex>()
                .Where(person => ints.Value.Contains(person.Age)))
            .Verify();

        [Fact]
        public virtual SettingsTask StepLabel_of_WithSideEffect_Aggregate_contains_vertex()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .WithSideEffect(stepLabel, [])
                .V<RichVertex>()
                .Limit(1)
                .Aggregate(stepLabel)
                .V<RichVertex>()
                .Where(person => stepLabel.Value.Contains(person))
                .Count()
                .Verify();
        }

        [Fact]
        public virtual SettingsTask StringKey() => _g
            .V<RichVertex>("id")
            .Verify();

        [Fact]
        public virtual SettingsTask Substring1() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring1_with_extension() => _g
            .Inject("1234567890")
            .Substring(2)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring10() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(^6..^2)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring11() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(^0..^6)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring12() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(6..^2)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring2() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(2, 3)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring2_with_extension() => _g
            .Inject("1234567890")
            .Substring(2, 3)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring3() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(2..6)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring3_with_extension() => _g
            .Inject("1234567890")
            .Substring(2..6)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring4() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(2..^3)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring5() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(^2..^6)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring6() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(^6..)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring7() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(2..^6)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring8() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(6..2)
            .Verify();

        [Fact]
        public virtual SettingsTask Substring9() => _g
            .Inject("1234567890")
            .AsString()
            .Substring(3..^2)
            .Verify();

        [Fact]
        public virtual SettingsTask SumGlobal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Sum()
            .Verify();

        [Fact]
        public virtual SettingsTask SumLocal() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Fold()
            .SumLocal()
            .Verify();

        [Fact]
        public virtual SettingsTask SumLocal_Where1() => _g
            .Inject(30, 70)
            .Fold()
            .SumLocal()
            .Where(x => x == 100)
            .Verify();

        [Fact]
        public virtual SettingsTask SumLocal_Where2() => _g
            .Inject(30, 60)
            .Fold()
            .SumLocal()
            .Where(x => x < 100)
            .Verify();

        [Fact]
        public virtual SettingsTask TailGlobal() => _g
            .Inject(42, 43, 44)
            .Tail(1)
            .Verify();

        [Fact]
        public virtual SettingsTask TailLocal() => _g
            .Inject(42, 43)
            .Fold()
            .TailLocal(1)
            .Verify();

        [Fact]
        public virtual SettingsTask ToLower() => _g
            .Inject("aBcDeFg")
            .AsString()
            .ToLower()
            .Verify();

        [Fact]
        public virtual SettingsTask ToLower_with_extension() => _g
            .Inject("aBcDeFg")
            .ToLower()
            .Verify();

        [Fact]
        public virtual SettingsTask ToUpper() => _g
            .Inject("aBcDeFg")
            .AsString()
            .ToUpper()
            .Verify();

        [Fact]
        public virtual SettingsTask ToUpper_with_extension() => _g
            .Inject("aBcDeFg")
            .ToUpper()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_branching_scalar() => _g
            .Inject(42)
            .Union(
                __ => __.Constant("43"),
                __ => __.Constant("44"))
            .Tree()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_for_code_coverage() => _g
            .V<RichVertex>()
            .Tree(_ => _
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age)
                .Of<RichVertex>().By(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_linear_scalar() => _g
            .Inject(42)
            .Constant("43")
            .Tree()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_mixed_entity_and_scalar() => _g
            .V<RichVertex>()
            .OutE<RichEdge>()
            .InV<SiblingVertex>()
            .Values(x => x.FoundingDate!)
            .Tree()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_scalar_root() => _g
            .Inject(42)
            .Tree()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_with_builder() => _g
            .V<RichVertex>()
            .OutE<RichEdge>()
            .InV<SiblingVertex>()
            .Values(x => x.FoundingDate!)
            .Tree(_ => _
                .Of<RichVertex>()
                .Of<RichEdge>()
                .Of<SiblingVertex>()
                .Of<DateTime>())
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_with_builder_and_modulator_on_last_Of() => _g
            .V<RichVertex>()
            .OutE<RichEdge>()
            .Where(x => x.Role != null)
            .Tree(_ => _
                .Of<RichVertex>()
                .Of<RichEdge>().By(x => x.Role!))
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_with_builder_and_modulators() => _g
            .V<RichVertex>()
            .OutE<RichEdge>()
            .Where(x => x.Role != null)
            .InV<SiblingVertex>()
            .Values(x => x.FoundingDate!)
            .Tree(_ => _
                .Of<RichVertex>()
                .Of<RichEdge>().By(x => x.Role!)
                .Of<SiblingVertex>()
                .Of<DateTime>())
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_with_explicit_cast() => _g
            .V<RichVertex>()
            .Tree()
            .Cast<Tree<RichVertex>>()
            .Verify();

        [Fact]
        public virtual SettingsTask Tree_with_generic_overload() => _g
            .V<RichVertex>()
            .Tree<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask Trim() => _g
            .Inject("  aBcDeFg  ")
            .AsString()
            .Trim()
            .Verify();

        [Fact]
        public virtual SettingsTask Trim_with_extension() => _g
            .Inject("  aBcDeFg  ")
            .Trim()
            .Verify();

        [Fact]
        public virtual SettingsTask TrimEnd() => _g
            .Inject("  aBcDeFg  ")
            .AsString()
            .TrimEnd()
            .Verify();

        [Fact]
        public virtual SettingsTask TrimEnd_with_extension() => _g
            .Inject("  aBcDeFg  ")
            .TrimEnd()
            .Verify();

        [Fact]
        public virtual SettingsTask TrimStart() => _g
            .Inject("  aBcDeFg  ")
            .AsString()
            .TrimStart()
            .Verify();

        [Fact]
        public virtual SettingsTask TrimStart_with_extension() => _g
            .Inject("  aBcDeFg  ")
            .TrimStart()
            .Verify();

        [Fact]
        public virtual SettingsTask Union() => _g
            .V<RichVertex>()
            .Union(
                __ => __.Out<RichEdge>(),
                __ => __.Out<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Union_different_types() => _g
            .V<RichVertex>()
            .Union(
                __ => __.Out<RichEdge>(),
                __ => __.OutE<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Union_different_types2() => _g
            .V<RichVertex>()
            .Union(
                __ => __
                    .Out<RichEdge>()
                    .Lower(),
                __ => __
                    .OutE<PropertyEdge>()
                    .Lower()
                    .Lower()
                    .Cast<object>())
            .Verify();

        [Fact]
        public virtual SettingsTask Until_Emit_Repeat() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>())
                .Emit()
                .Repeat(__ => __
                    .InE().OutV().Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask Until_Repeat_Emit() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>())
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>())
                .Emit())
            .Verify();

        [Fact]
        public virtual SettingsTask UntilRepeat() => _g
            .V<RichVertex>()
            .Cast<object>()
            .Loop(_ => _
                .Until(__ => __
                    .V<SiblingVertex>()
                    .Cast<object>())
                .Repeat(__ => __
                    .InE()
                    .OutV()
                    .Cast<object>()))
            .Verify();

        [Fact]
        public virtual SettingsTask UntilRepeat_false()
        {
            var empty = Array.Empty<int>();

            return _g
                .V<RichVertex>()
                .Loop(_ => _
                    .Until(__ => __
                        .Where(x => empty.Contains(x.Age)))
                    .Repeat(__ => __
                        .InE()
                        .OutV<RichVertex>()))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UntilRepeat_false_on_element()
        {
            var empty = Array.Empty<object>();

            return _g
                .V<RichVertex>()
                .Loop(_ => _
                    .Until(__ => __
                        .Where(x => empty.Contains(x)))
                    .Repeat(__ => __
                        .InE()
                        .OutV<RichVertex>()))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Update_Vertex_And_Edge_No_Config()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var edgeNow = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };
            var worksFor = new RichEdge { From = edgeNow, To = edgeNow, Role = "Admin" };

            return _g
                .V<RichVertex>(GetId(1000))
                .Update(person)
                .OutE<RichEdge>()
                .Update(worksFor)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Update_Vertex_And_Edge_With_Config()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var edgeNow = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };
            var worksFor = new RichEdge { From = edgeNow, To = edgeNow, Role = "Admin" };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreOnUpdate(p => p.Age)
                                .IgnoreAlways(p => p.Name)))
                        .ConfigureEdges(_ => _
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreAlways(p => p.From)
                                .IgnoreOnUpdate(p => p.Role)))))
                .V<RichVertex>(GetId(1000))
                .Update(person)
                .OutE<RichEdge>()
                .Update(worksFor)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateE_With_Ignored()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureEdges(_ => _
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreAlways(p => p.From)
                                .IgnoreAlways(p => p.Role)))))
                .E<RichEdge>()
                .Update(new RichEdge { From = now, To = now, Role = "Admin" })
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateE_With_Mixed()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureEdges(_ => _
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreAlways(p => p.From)
                                .IgnoreOnUpdate(p => p.Role)))))
                .E<RichEdge>()
                .Update(new RichEdge { From = now, To = now, Role = "Admin" })
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateE_With_Readonly()
        {
            var now = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureEdges(_ => _
                            .ConfigureElement<RichEdge>(conf => conf
                                .IgnoreOnUpdate(p => p.From)
                                .IgnoreOnUpdate(p => p.Role)))))
                .E<RichEdge>()
                .Update(new RichEdge { From = now, To = now, Role = "Admin" })
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateV_No_Config()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);

            return _g
                .V<RichVertex>(GetId(1000))
                .Update(new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now, PhoneNumbers = [new VertexProperty<string>("012345")]
                })
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateV_With_Ignored()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreAlways(p => p.Age)
                                .IgnoreAlways(p => p.Enum)))))
                .V<RichVertex>(GetId(1000))
                .Update(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateV_With_Mixed()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreOnUpdate(p => p.Age)
                                .IgnoreAlways(p => p.Enum)))))
                .V<RichVertex>(GetId(1000))
                .Update(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask UpdateV_With_Readonly()
        {
            var now = new DateTimeOffset(2020, 4, 7, 14, 43, 36, TimeSpan.Zero);
            var person = new RichVertex { Age = 21, Enum = SomeEnum.Zero, Name = "Marko", RegistrationDate = now };

            return _g
                .ConfigureEnvironment(env => env
                    .ConfigureModel(model => model
                        .ConfigureVertices(_ => _
                            .ConfigureElement<RichVertex>(conf => conf
                                .IgnoreOnUpdate(p => p.Age)
                                .IgnoreOnUpdate(p => p.Enum)))))
                .V<RichVertex>(GetId(1000))
                .Update(person)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask V_Both() => _g
            .V()
            .Both<Edge>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_Both_2() => _g
           .V()
           .Both<RichEdge, EmptyEdge>()
           .Verify();

        [Fact]
        public virtual SettingsTask V_Both_3() => _g
           .V()
           .Both<RichEdge, EmptyEdge, PropertyEdge>()
           .Verify();

        [Fact]
        public virtual SettingsTask V_Both_typed() => _g
            .E()
            .BothV<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_BothE() => _g
            .V()
            .BothE<Edge>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_BothE_2() => _g
            .V()
            .BothE<RichEdge, EmptyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_BothE_3() => _g
            .V()
            .BothE<RichEdge, EmptyEdge, PropertyEdge>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_BothV() => _g
            .E()
            .BothV()
            .Verify();

        [Fact]
        public virtual SettingsTask V_IAuthority() => _g
            .ConfigureEnvironment(env => env
                .ConfigureModel(model => model
                    .ConfigureVertices(_ => _
                        .ConfigureElement<AbstractVertex>(__ => __
                            .ConfigureName(x => x.Name, "n")))))
            .V<IAbstractVertex>()
            .Where(x => x.Name!.Value == "some name")
            .Verify();

        [Fact]
        public virtual SettingsTask V_InE_InV() => _g
            .V()
            .InE()
            .InV()
            .Verify();

        [Fact]
        public virtual SettingsTask V_InE_InV_typed() => _g
            .V()
            .InE()
            .InV<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_InE_OtherV() => _g
           .V()
           .InE()
           .OtherV()
           .Verify();

        [Fact]
        public virtual SettingsTask V_InE_OtherV_typed() => _g
           .V()
           .InE()
           .OtherV<RichVertex>()
           .Verify();

        [Fact]
        public virtual SettingsTask V_of_abstract_type() => _g
            .V<AbstractVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_of_all_types1() => _g
            .V<object>()
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask V_of_all_types2() => _g
            .V()
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask V_of_concrete_type() => _g
            .V<RichVertex>()
            .Verify();

        [Fact]
        public virtual SettingsTask V_single_untyped() => _g
            .V(GetId(0))
            .Verify();

        [Fact]
        public virtual SettingsTask V_untyped() => _g
            .V()
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask Value() => _g
            .V()
            .Properties()
            .Value()
            .Verify();

        [Fact]
        public virtual SettingsTask ValueMap_typed() => _g
            .V<RichVertex>()
            .ValueMap(x => x.Age)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_1_member() => _g
             .V<RichVertex>()
             .Values(x => x.Age)
             .Verify();

        [Fact]
        public virtual SettingsTask Values_2_members() => _g
            .V<RichVertex>()
            .Values(x => x.Name!, x => x.Id!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_3_members() => _g
            .V<RichVertex>()
            .Values(x => x.Name!, x => x.Enum!, x => x.Id!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_id_member() => _g
            .V<RichVertex>()
            .Values(x => x.Id!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_no_member() => _g
            .V<RichVertex>()
            .Values()
            .Verify();

        [Fact]
        public virtual SettingsTask Values_of_Edge() => _g
            .E<PropertyEdge>()
            .Values(x => x.Since!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_of_Vertex1() => _g
            .V<RichVertex>()
            .Values(x => x.Name!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_of_Vertex2() => _g
            .V<RichVertex>()
            .Values(x => x.Name!)
            .Verify();

        [Fact]
        public virtual SettingsTask Values_ToString() => _g
            .V<RichVertex>()
            .Values(x => x.Name!.ToString())
            .Verify();

        [Fact]
        public virtual SettingsTask VertexProperties_Where_label() => _g
            .V<SiblingVertex>()
            .Properties(x => x.Locations!)
            .Where(x => x.Label == "Locations")
            .Verify();

        [Fact]
        public virtual SettingsTask Where_anonymous() => _g
            .V<RichVertex>()
            .Where(_ => _)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_array_does_not_intersect_property_array() => _g
            .V<SiblingVertex>()
            .Where(t => !new[] { "+4912345", "+4923456" }.Intersect(t.PhoneNumbers!).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_array_intersects_property_aray() => _g
            .V<SiblingVertex>()
            .Where(t => new[] { "+4912345", "+4923456" }.Intersect(t.PhoneNumbers!).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_bool_property_explicit_comparison1() => _g
            .V<ScalarVertex>()
            // ReSharper disable once RedundantBoolCompare
            .Where(t => t.Enabled == true)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_bool_property_explicit_comparison2() => _g
            .V<ScalarVertex>()
            .Where(t => t.Enabled == false)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_bool_property_implicit_comparison1() => _g
            .V<ScalarVertex>()
            .Where(t => t.Enabled)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_bool_property_implicit_comparison2() => _g
            .V<ScalarVertex>()
            .Where(t => !t.Enabled)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_cast_property_ToString() => _g
            .V<MetaPropertyVertex>()
            .Where(x => ((Exception)(object)x.CountryCallingCode!).ToString() == "+49")
            .Verify();

        [Fact]
        public virtual SettingsTask Where_complex_logical_expression() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value == "Marko" && (t.Age == 21 || t.Age == 99))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_complex_logical_expression_with_null() => _g
            .V<RichVertex>()
            .Where(t => t.Name == null && (t.Age == 36 || t.Age == 99))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_conjunction() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 36 && t.Age == 42)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_conjunction_optimizable() => _g
            .V<RichVertex>()
            .Where(t => (t.Age == 36 && t.Name!.Value == "Hallo") && t.Age == 42)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_conjunction_with_different_fields() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value == "Marko" && t.Age == 21)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_constant_bool() => _g
            .Inject(42)
            // ReSharper disable once RedundantBoolCompare
            .Where(t => true)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_constant_bool_false() => _g
            .Inject(42)
            // ReSharper disable once RedundantBoolCompare
            .Where(t => false)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_constant_bool_field()
        {
            var t = true;

            return _g
                .Inject(42)
                // ReSharper disable once RedundantBoolCompare
                .Where(x => t)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_constant_bool_field_false()
        {
            var f = false;

            return _g
                .Inject(42)
                // ReSharper disable once RedundantBoolCompare
                .Where(x => f)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_converted_Id_equals_constant()
        {
            var id = Convert.ToInt32(GetId(1000), CultureInfo.InvariantCulture);

            return _g
                .V<RichVertex>()
                .Where(t => (int)t.Id! == id)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_current_element_equals_stepLabel1() => _g
            .V<SimpleVertex>()
            .As((__, l) => __
                .V<SimpleVertex>()
                .Where(l2 => l2 == l.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_current_element_equals_stepLabel2() => _g
            .V<SimpleVertex>()
            .As((__, l) => __
                .V<SimpleVertex>()
                .Where(l2 => l.Value == l2))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_current_element_not_equals_stepLabel1() => _g
            .V<SimpleVertex>()
            .As((__, l) => __
                .V<SimpleVertex>()
                .Where(l2 => l2 != l.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_current_element_not_equals_stepLabel2() => _g
            .V<SimpleVertex>()
            .As((__, l) => __
                .V<SimpleVertex>()
                .Where(l2 => l.Value != l2))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_discard_traversal() => _g
            .V<RichVertex>()
            .Where(_ => _.Discard())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_disjunction() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 21 || t.Age == 42)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_disjunction_with_different_fields() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value == "Marko" || t.Age == 42)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_empty_array_does_not_intersect_property_array() => _g
            .V<SiblingVertex>()
            .Where(t => !Array.Empty<string>().Intersect(t.PhoneNumbers!).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_empty_array_intersects_property_array() => _g
            .V<SiblingVertex>()
            .Where(t => Array.Empty<string>().Intersect(t.PhoneNumbers!).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Has() => _g
            .V<RichVertex>()
            .Where(__ => __
               .Where(t => t.Age == 21))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_has_conjunction_of_three() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 36 && t.Age == 42 && t.Age == 99)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_has_disjunction_of_three() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 21 || t.Age == 42 || t.Age == 99)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_has_disjunction_of_three_with_or() => _g
            .V<RichVertex>()
            .Or(
                __ => __.Where(t => t.Age == 21),
                __ => __.Where(t => t.Age == 42),
                __ => __.Where(t => t.Age == 99))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Id_equals_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Id == GetId(1000))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Id_equals_toStringed_Guid() => _g
            .V<SimpleVertex>()
            .Where(t => (string?)t.Id == Guid.Parse("{105A7662-6400-4723-A08A-6837B8FEA6E6}").ToString())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_identity() => _g
            .V<RichVertex>()
            .Where(_ => _.Identity())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_identity_with_type_change() => _g
            .V<RichVertex>()
            .Where(_ => _.OfType<AbstractVertex>())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_not_discard() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Not(_ => _
                    .Discard()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_nullable_enum_property_equals_null() => _g
            .V<RichVertex>()
            .Where(t => t.Enum == null)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_nullable_enum_property_not_equals_null() => _g
            .V<RichVertex>()
            .Where(t => t.Enum != null)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Nullable_equals_nullable()
        {
            DateTime? dateTime = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .V<RichVertex>()
                .Where(t => t.RegistrationDate!.Value == dateTime)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_Nullable_equals_nullable_null()
        {
            DateTime? dateTime = null;

            return _g
                .V<RichVertex>()
                .Where(t => t.RegistrationDate!.Value == dateTime)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_Nullable_equals_nullable_null_Value()
        {
            DateTime? dateTime = null;

            return _g
                .V<RichVertex>()
                .Where(t => t.RegistrationDate!.Value == dateTime!.Value)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_Nullable_equals_nullable_Value()
        {
            DateTime? dateTime = new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc);

            return _g
                .V<RichVertex>()
                .Where(t => t.RegistrationDate!.Value == dateTime.Value)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_Nullable_Value() => _g
            .V<RichVertex>()
            .Where(t => t.RegistrationDate!.Value == new DateTime(2020, 4, 7, 14, 43, 36, DateTimeKind.Utc))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_or_dead_traversal() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Or(_ => _
                    .Where(x => Array.Empty<object>().Contains(x.Id))))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_or_discard_traversal() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Or(_ => _
                    .Discard()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_or_identity() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Or(_ => _))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_out_vertex_property() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Out<RichEdge>()
                .OfType<SiblingVertex>()
                .Values(x => x.Name!.Value)
                .Where(x => x == "MyCompany"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_outside_model() => _g
            .ConfigureEnvironment(env => env
                .UseModel(GraphModel.FromBaseTypes<VertexWithStringId, EdgeWithStringId>()))
            .V<VertexWithStringId>()
            .Where(x => x.Id == (object)GetId(1020))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_properties_length() => _g
            .V<RichVertex>()
            .Where(t => t.PhoneNumbers!.Length == 3)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_contains_element() => _g
            .V<SiblingVertex>()
            .Where(t => t.PhoneNumbers!.Contains("+4912345"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_contains_stepLabel() => _g
            .Inject("+4912345")
            .As((__, t) => __
                .V<SiblingVertex>()
                .Where(c => c.PhoneNumbers!.Contains(t.Value)))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_does_not_contain_element() => _g
            .V<SiblingVertex>()
            .Where(t => !t.PhoneNumbers!.Contains("+4912345"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_does_not_intersect_array() => _g
            .V<SiblingVertex>()
            .Where(t => !t.PhoneNumbers!.Intersect(new[] { "+4912345", "+4923456" }).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_does_not_intersect_empty_array() => _g
            .V<SiblingVertex>()
            .Where(t => !t.PhoneNumbers!.Intersect(Array.Empty<string>()).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_intersects_array1() => _g
            .V<SiblingVertex>()
            .Where(t => t.PhoneNumbers!.Intersect(new[] { "+4912345", "+4923456" }).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_intersects_array2() => _g
            .V<SiblingVertex>()
            .Where(t => new[] { "+4912345", "+4923456" }.Intersect(t.PhoneNumbers!).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_intersects_empty_array() => _g
            .V<SiblingVertex>()
            .Where(t => t.PhoneNumbers!.Intersect(Array.Empty<string>()).Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_intersects_stepLabel1() => _g
            .Inject("+4912345")
            .Fold()
            .As((__, t) => __
                .V<SiblingVertex>()
                .Where(c => c.PhoneNumbers!.Intersect(t.Value).Any()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_intersects_stepLabel2() => _g
            .Inject("+4912345")
            .Fold()
            .As((__, t) => __
                .V<SiblingVertex>()
                .Where(c => t.Value.Intersect(c.PhoneNumbers!).Any()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_is_empty() => _g
            .V<SiblingVertex>()
            .Where(t => !t.PhoneNumbers!.Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_array_is_not_empty() => _g
            .V<SiblingVertex>()
            .Where(t => t.PhoneNumbers!.Any())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_compared_to_string_always_false() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") < -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_compared_to_string_always_true() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") >= -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_false() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") > 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_false_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") == 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_false_3() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") > 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_false_4() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") >= 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_true() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") <= 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_true_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") < 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_always_true_3() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") <= 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_not_always_false_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") != 2)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_with_cast_enum_on_field()
        {
            var variable = new
            {
                Field = ListSortDirection.Ascending
            };

            return _g
                .V<RichVertex>()
                .Where(t => t.Name!.Value.CompareTo("Marko") == (int)variable.Field)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_with_cast_enum_variable()
        {
            var variable = ListSortDirection.Ascending;

            return _g
                .V<RichVertex>()
                .Where(t => t.Name!.Value.CompareTo("Marko") == (int)variable)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_comparison_to_string_with_variable()
        {
            var variable = 0;

            return _g
                .V<RichVertex>()
                .Where(t => t.Name!.Value.CompareTo("Marko") == variable)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_contains_constant_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Contains("49"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_contains_constant_with_TextP_support_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Contains("49", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_contains_empty_string_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Contains(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_contains_empty_string_with_TextP_support_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Contains("", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_contains_empty_string_without_TextP_support() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(c => c
                    .SetValue(GremlinqOption.DisabledTextPredicates, DisabledTextPredicates.StartingWith)))
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Contains(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ends_with_constant_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.EndsWith("49"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ends_with_constant_with_TextP_support_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.EndsWith("49", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ends_with_empty_string_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.EndsWith(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ends_with_empty_string_with_TextP_support_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.EndsWith("", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ends_with_empty_string_without_TextP_support() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(c => c
                    .SetValue(GremlinqOption.DisabledTextPredicates, DisabledTextPredicates.EndingWith)))
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.EndsWith(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 21)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_constant_with_Equals() => _g
            .V<RichVertex>()
            .Where(t => t.Age.Equals(21))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_converted_expression() => _g
            .V<RichVertex>()
            .Where(t => (object)t.Age == (object)21)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_expression()
        {
            const int i = 18;

            return _g
                .V<RichVertex>()
                .Where(t => t.Age == i + 3)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_equals_local_string_constant()
        {
            var local = GetId(1001);

            return _g
                .V<RichVertex>()
                .Where(t => t.Id == local)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_equals_stepLabel() => _g
            .Inject("en")
            .As((__, l) => __
                .V<SimpleVertex>()
                .Where(l2 => l2.IetfLanguageTag == l.Value)
                .Order(b => b
                    .By(x => x.Id)))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Marko") == 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_equals_value_of_anonymous_object()
        {
            var local = new { Value = GetId(1001) };

            return _g
                .V<RichVertex>()
                .Where(t => t.Id == local.Value)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_greater_or_equal_string_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Marko") > -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_greater_than_or_equal_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Marko") >= 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_greater_than_or_equal_string_with_IComparable() => _g
            .V<RichVertex>()
            // ReSharper disable once RedundantCast
            .Where(t => ((IComparable<string>)t.Name!.Value).CompareTo("Marko") >= 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_greater_than_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Bob") > 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_greater_than_string_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Bob") == 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_greater_than_string_3() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Bob") >= 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_contained_in_array() => _g
            .V<RichVertex>()
            .Where(t => new[] { 21, 37, 38 }.Contains(t.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_contained_in_empty_enumerable()
        {
            var enumerable = Enumerable.Empty<int>();

            return _g
                .V<RichVertex>()
                .Where(t => enumerable.Contains(t.Age))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_contained_in_enumerable()
        {
            var enumerable = new[] { "21", "37", "38" }
                .Select(int.Parse);

            return _g
                .V<RichVertex>()
                .Where(t => enumerable.Contains(t.Age))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_contained_in_list() => _g
            .V<RichVertex>()
            .Where(t => new List<int> { 21, 37, 38 }.Contains(t.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_greater_or_equal_than_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age >= 21)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_greater_than_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age > 20)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_greater_than_or_equal_stepLabel() => _g
            .Inject(20)
            .As((__, a) => __
                .V<RichVertex>()
                .Where(l2 => l2.Age >= a.Value)
                .Values(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_greater_than_or_equal_stepLabel_value() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Values(x => x.Age))
            .Order(b => b
                .By(x => x.Age))
            .As((__, person1) => __
                .Map(__ => __
                    .V<RichVertex>()
                    .Where(_ => _
                        .Values(x => x.Age))
                    .Where(person2 => person2.Age >= person1.Value.Age)
                    .Order(b => b
                        .By(x => x.Age))
                    .Values(x => x.Age)
                    .Fold()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_greater_than_stepLabel() => _g
            .Inject(20, 22)
            .As((__, a) => __
                .V<RichVertex>()
                .Where(l2 => l2.Age > a.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_lower_or_equal_than_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age <= 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_lower_than_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age < 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_lower_than_or_equal_stepLabel() => _g
            .Inject(36)
            .As((__, a) => __
                .V<RichVertex>()
                .Where(l2 => l2.Age <= a.Value)
                .Values(x => x.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_lower_than_stepLabel() => _g
            .Inject(20, 22)
            .As((__, a) => __
                .V<RichVertex>()
                .Where(l2 => l2.Age < a.Value))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_not_contained_in_array() => _g
            .V<RichVertex>()
            .Where(t => !new[] { 36, 37, 38 }.Contains(t.Age))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_not_contained_in_empty_enumerable()
        {
            var enumerable = Enumerable.Empty<int>();

            return _g
                .V<RichVertex>()
                .Where(t => !enumerable.Contains(t.Age))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_not_contained_in_enumerable()
        {
            var enumerable = new[] { "36", "37", "38" }
                .Select(int.Parse);

            return _g
                .V<RichVertex>()
                .Where(t => !enumerable.Contains(t.Age))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_not_present() => _g
            .V<RichVertex>()
            .Where(t => t.Name == null)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_constant() => _g
            .V<MetaPropertyVertex>()
            .Where(c => "+49123".StartsWith(c.CountryCallingCode!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_constant_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => "+49123".StartsWith(c.CountryCallingCode!, StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_empty_string() => _g
            .V<MetaPropertyVertex>()
            .Where(c => "".StartsWith(c.CountryCallingCode!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_empty_string_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => "".StartsWith(c.CountryCallingCode!, StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_expression()
        {
            const string str = "+49123xxx";

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => str.Substring(0, 6).StartsWith(c.CountryCallingCode!))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_expression_case_insensitive()
        {
            const string str = "+49123xxx";

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => str.Substring(0, 6).StartsWith(c.CountryCallingCode!, StringComparison.OrdinalIgnoreCase))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_UriToString()
        {
            var uri = new Uri("+49123", UriKind.Relative);

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => uri.ToString().StartsWith(c.CountryCallingCode!))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_variable()
        {
            const string str = "+49123";

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => str.StartsWith(c.CountryCallingCode!))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_prefix_of_variable_case_insensitive()
        {
            const string str = "+49123";

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => str.StartsWith(c.CountryCallingCode!, StringComparison.OrdinalIgnoreCase))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_property_is_present() => _g
            .V<RichVertex>()
            .Where(t => t.Name != null)
            .Verify();

        [Fact]
        public virtual async Task Where_property_is_superstring_of_constant() => _g
            .V<MetaPropertyVertex>()
            .Invoking(_ => _
                .Where(c => "+49123".Contains(c.CountryCallingCode!)))
            .Should()
            .Throw<ExpressionNotSupportedException>();

        [Fact]
        public virtual SettingsTask Where_property_lower_than_or_equal_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") <= 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_lower_than_or_equal_string_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") < 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_lower_than_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") < 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_lower_than_string_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") <= -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_lower_than_string_3() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") == -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_not_equals_constant() => _g
            .V<RichVertex>()
            .Where(t => t.Age != 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_not_equals_string() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") != 0)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_not_greater_than_string_2() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Some name") != 1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_not_lower_than_string_3() => _g
            .V<RichVertex>()
            .Where(t => t.Name!.Value.CompareTo("Marko") != -1)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_starts_with_char_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith('+'))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_starts_with_constant_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith("+4"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_starts_with_constant_without_TextP_support() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(c => c
                    .SetValue(GremlinqOption.DisabledTextPredicates, DisabledTextPredicates.StartingWith)))
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith("+4"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_starts_with_empty_string_with_TextP_support() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_starts_with_empty_string_without_TextP_support() => _g
            .ConfigureEnvironment(env => env
                .ConfigureOptions(c => c
                    .SetValue(GremlinqOption.DisabledTextPredicates, DisabledTextPredicates.StartingWith)))
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith(""))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_ToString() => _g
            .V<MetaPropertyVertex>()
            .Where(x => x.CountryCallingCode!.ToString() == "+49")
            .Verify();

        [Fact]
        public virtual SettingsTask Where_property_traversal() => _g
            .V<RichVertex>()
            .Where(
                x => x.Age,
                _ => _
                    .Inject(36))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_scalar_element_equals_constant() => _g
            .V<RichVertex>()
            .Values(x => x.Age)
            .Where(_ => _ == 21)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_sequential() => _g
            .V<RichVertex>()
            .Where(t => t.Age == 36)
            .Where(t => t.Age == 42)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_source_expression_on_both_sides1() => _g
            .V<MetaPropertyVertex>()
            .Where(x => x.Name != null)
            .Where(x => x.CountryCallingCode != null)
            .Where(t => t.Name!.Value == t.CountryCallingCode)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_source_expression_on_both_sides2() => _g
            .E<RichEdge>()
            .Where(x => x.From < x.To)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_stepLabel_equals_stepLabel_property() => _g
            .Inject(20, 22)
            .As((__, age) => __
                .V<RichVertex>()
                .As((__, person) => __
                    .Where(p => age.Value < person.Value.Age)))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_stepLabel_is_lower_than_stepLabel() => _g
            .Inject(SomeEnum.Zero, SomeEnum.One)
            .As((__, gender2) => __
                .V<RichVertex>()
                .Where(__ => __
                    .As((__, _) => __
                        .Values(x => x.Enum!)
                        .As((__, gender1) => __
                            .Where(p => gender1.Value < gender2.Value)))))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_stepLabel_property_equals_stepLabel() => _g
            .Inject(20, 22)
            .As((__, age) => __
                .V<RichVertex>()
                .As((__, person) => __
                    .Where(p => person.Value.Age < age.Value)))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_stepLabel_value_is_greater_than_or_equal_stepLabel_value() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Values(x => x.Age))
            .As((__, person1) => __
                .V<RichVertex>()
                .Where(_ => _
                    .Values(x => x.Age))
                .As((__, person2) => __
                    .Where(_ => person1.Value.Age >= person2.Value.Age)))
            .Count()
            .Verify();

        [Fact]
        public virtual SettingsTask Where_string_property_equals() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Equals("+49"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_string_property_equals_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.Equals("+49", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_string_property_startsWith() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith("+4"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_string_property_startsWith_case_insensitive() => _g
            .V<MetaPropertyVertex>()
            .Where(c => c.CountryCallingCode!.StartsWith("+4", StringComparison.OrdinalIgnoreCase))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_traversal() => _g
            .V<RichVertex>()
            .Where(_ => _.Out<PropertyEdge>())
            .Verify();

        [Fact]
        public virtual SettingsTask Where_true() => _g
            .V<RichVertex>()
            .Where(_ => true)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_greater_than_null() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => (int)(object)x > (int)(object)null!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_greater_than_null_variable()
        {
            string? variable = null;

            return _g
                .V<RichVertex>()
                .Where(__ => __
                    .Values(x => x.Name!.Value)
                    .Where(x => (int)(object)x > (int)(object)variable!))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_not_null_and_string() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x != null! && x == "Marko"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_not_null_or_string() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x != null! || x == "hello"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == null!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null_and_string() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == null! && x == "hello"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null_and_string_reversed() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == "hello" && x == null!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null_in2() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(__ => __
                    .Where(x => x == null)))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null_or_string() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == null! || x == "Marko"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_value_of_property_is_null_or_string_reversed() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == "Marko" || x == null!))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Values_Id_Where()
        {
            var vertexId = Convert.ToInt64(GetId(1000), CultureInfo.InvariantCulture);

            return _g
                .V<RichVertex>()
                .Where(x => x
                    .Values(x => x.Id!)
                    .Where(id => (long)id! == vertexId))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_Values_Label_Where() => _g
            .V<Vertex>()
            .Where(x => x
                .Values(x => x.Label!)
                .Where(label => label == "RichVertex"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Values_Or_WhereWhere() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Or(
                    __ => __.Where(x => x! == null!),
                    __ => __.Where(x => (object)x! == "")))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Values_Where() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Age)
                .Where(age => age > 20))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Values_WhereWhere() => _g
            .V<RichVertex>()
            .Where(__ => __
                .Values(x => x.Name!.Value)
                .Where(x => x == "hallo1")
                .Where(x => x == "hallo2"))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_variable_bool_property_false()
        {
            var anon = new
            {
                Prop = false
            };

            return _g
                .Inject(42)
                .Where(x => anon.Prop)
                .Constant(false)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_variable_bool_property_true()
        {
            var anon = new
            {
                Prop = true
            };

            return _g
                .Inject(42)
                .Where(x => anon.Prop)
                .Constant(true)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_VertexProperty_Id() => _g
            .V<RichVertex>()
            .Where(x => (int)x.Name!.Id! == 36)
            .Verify();

        [Fact]
        public virtual SettingsTask Where_VertexProperty_starts_with_constant_with_TextP_support_indirection()
        {
            var tuple = ("GE", 36);

            return _g
                .V<MetaPropertyVertex>()
                .Where(c => c.Name!.Value.StartsWith(tuple.Item1))
                .Verify();
        }

        [Fact]
        public virtual SettingsTask Where_VertexProperty_Value1() => _g
            .V<RichVertex>()
            .Where(x => x.Name!.Value == "Marko")
            .Verify();

        [Fact]
        public virtual SettingsTask Where_VertexProperty_Value2() => _g
            .V<RichVertex>()
            .Where(x => ((string)(object)x.Name!.Value) == "Marko")
            .Verify();

        [Fact]
        public virtual SettingsTask Where_Where() => _g
            .V<RichVertex>()
            .Where(_ => _
                .Where(_ => _.Out()))
            .Verify();

        [Fact]
        public virtual SettingsTask Where_with_nested_as() => _g
            .V<SiblingVertex>()
            .Where(__ => __
                .As((__, _) => __))
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect_assigns_projection()
        {
            var stepLabel = new StepLabel<IArrayGremlinQuery<RichVertex[], RichVertex, IVertexGremlinQuery<RichVertex>>, RichVertex[]>();

            return _g
                .WithSideEffect(stepLabel, [])
                .V<RichVertex>()
                .Aggregate(stepLabel)
                .Fold()
                .Select(stepLabel)
                .Verify();
        }

        [Fact]
        public virtual SettingsTask WithSideEffect_continuation() => _g
            .WithSideEffect(
                36,
                (__, _) => __.V())
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect_empty_array() => _g
            .WithSideEffect("sideEffectLabel", Array.Empty<Vertex>())
            .V()
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect_label_can_be_selected() => _g
            .WithSideEffect(
                36,
                (__, label) => __
                    .V()
                    .Select(label))
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect_Override() => _g
            .WithSideEffect("stepLabel", "sideEffect1")
            .WithSideEffect("stepLabel", "sideEffect2")
            .Inject(0)
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect_Override_with_other_key_between()
        {
            var x = new StepLabel<IArrayGremlinQuery<int[], int, IGremlinQuery<int>>, int[]>();
            var y = new StepLabel<int[]>();

            // The other key keeps the two withSideEffect() of x apart, so that both reach the server.
            return _g
                .WithSideEffect(x, [])
                .WithSideEffect(y, [])
                .WithSideEffect(x, [2])
                .Inject(0)
                .Select(x)
                .Unfold()
                .Verify();
        }

        [Fact]
        public virtual SettingsTask WithSideEffect_Single_Inject_V() => _g
            .WithSideEffect("stepLabel", "sideEffect")
            .Inject(42)
            .V()
            .Verify();

        [Fact]
        public virtual SettingsTask WithSideEffect1()
        {
            var stepLabel = new StepLabel<int>();

            return _g
                .WithSideEffect(stepLabel, 36)
                .V()
                .Verify();
        }

        [Fact]
        public virtual SettingsTask WithSideEffect2() => _g
            .WithSideEffect("sideEffectLabel", 36)
            .V()
            .Verify();
    }
}
