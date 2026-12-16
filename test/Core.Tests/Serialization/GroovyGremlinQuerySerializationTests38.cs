using ExRam.Gremlinq.Core.Serialization;
using ExRam.Gremlinq.Providers.Core;
using ExRam.Gremlinq.Tests.Fixtures;
using ExRam.Gremlinq.Tests.Infrastructure;

namespace ExRam.Gremlinq.Core.Tests
{
    /// <summary>
    /// The facts of <see cref="QueryExecutionTestsBase"/> written as a Groovy script for TinkerPop 3.8.2 only.
    /// Owns the snapshots of the facts that 3.8 writes differently and verifies every other fact against
    /// <see cref="GroovyGremlinQuerySerializationTests"/>.
    /// </summary>
    public sealed class GroovyGremlinQuerySerializationTests38 : GroovyGremlinQuerySerializationTestsBase, IClassFixture<GroovyGremlinQuerySerializationTests38.Fixture>, ISourceFileNameProvider<GroovyGremlinQuerySerializationTests38>
    {
        public sealed class Fixture : GroovyGremlinQuerySerializationFixture
        {
            protected override IGremlinQuerySource TransformQuerySource(IGremlinQuerySource g) => base
                .TransformQuerySource(g)
                .ConfigureEnvironment(env => env
                    .ConfigureServerCompatibilityRange(_ => VersionRange.From(TinkerPopVersions.V3_8_2, TinkerPopVersions.V3_8_2)));
        }

        public GroovyGremlinQuerySerializationTests38(Fixture fixture) : base(fixture, new SerializingVerifier<GroovyGremlinScript>())
        {
        }

        public static string GetSourceFileName() => SourceFileName.OfThis();

        // 3.8 renamed none() to discard():
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#none-and-discard
        public override SettingsTask And_discard() => base.And_discard().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask And_discard_with_sideEffect() => base.And_discard_with_sideEffect().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Discard() => base.Discard().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Discard_Discard() => base.Discard_Discard().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Or_discard_with_sideEffect() => base.Or_discard_with_sideEffect().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Project2_guarded() => base.Project2_guarded().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Project3_Select2_unguarded() => base.Project3_Select2_unguarded().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Project3_unguarded() => base.Project3_unguarded().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Project4_unguarded() => base.Project4_unguarded().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_constant_bool_false() => base.Where_constant_bool_false().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_constant_bool_field_false() => base.Where_constant_bool_field_false().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_discard_traversal() => base.Where_discard_traversal().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_empty_array_intersects_property_array() => base.Where_empty_array_intersects_property_array().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_or_dead_traversal() => base.Where_or_dead_traversal().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_or_discard_traversal() => base.Where_or_discard_traversal().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_array_intersects_empty_array() => base.Where_property_array_intersects_empty_array().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_compared_to_string_always_false() => base.Where_property_compared_to_string_always_false().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false() => base.Where_property_comparison_to_string_always_false().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_2() => base.Where_property_comparison_to_string_always_false_2().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_3() => base.Where_property_comparison_to_string_always_false_3().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_4() => base.Where_property_comparison_to_string_always_false_4().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_is_contained_in_empty_enumerable() => base.Where_property_is_contained_in_empty_enumerable().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_variable_bool_property_false() => base.Where_variable_bool_property_false().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        // 3.8 removed has(key, traversal). The server still accepts it, but the traversal never matches:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#removal-of-has-key-traversal
        public override SettingsTask StepLabel_of_array_contains_element() => base.StepLabel_of_array_contains_element().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask StepLabel_of_array_contains_element_graphson() => base.StepLabel_of_array_contains_element_graphson().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask StepLabel_of_object_array_contains_element() => base.StepLabel_of_object_array_contains_element().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_array_contains_stepLabel() => base.Where_property_array_contains_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_array_intersects_stepLabel1() => base.Where_property_array_intersects_stepLabel1().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_array_intersects_stepLabel2() => base.Where_property_array_intersects_stepLabel2().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_equals_stepLabel() => base.Where_property_equals_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_is_greater_than_or_equal_stepLabel() => base.Where_property_is_greater_than_or_equal_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_is_greater_than_stepLabel() => base.Where_property_is_greater_than_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_is_lower_than_or_equal_stepLabel() => base.Where_property_is_lower_than_or_equal_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_is_lower_than_stepLabel() => base.Where_property_is_lower_than_stepLabel().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Where_property_traversal() => base.Where_property_traversal().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        // 3.8 removed aggregate(local, x), the server knows no such method. local(aggregate(x)) takes its place:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#removal-of-aggregate-with-scope-and-store
        public override SettingsTask Aggregate_Local() => base.Aggregate_Local().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Aggregate_Local_with_existing_step() => base.Aggregate_Local_with_existing_step().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        // 3.8's choose() passes unmatched and unproductive traversers through, where 3.7 filters the unmatched ones and fails
        // on the unproductive ones. option(none, discard()) without a default filters the unmatched ones and
        // option(unproductive, fail(…)) fails on the unproductive ones:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#choose-semantics
        public override SettingsTask Choose_one_case() => base.Choose_one_case().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Choose_only_default_case() => base.Choose_only_default_case().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Choose_two_cases() => base.Choose_two_cases().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Choose_two_cases_default() => base.Choose_two_cases_default().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        public override SettingsTask Choose_unproductive() => base.Choose_unproductive().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        // These facts exist only from 3.8 on; their queries are in ChooseUnproductiveCaseQueries/AsNumberQueries.
        [Fact]
        public SettingsTask Choose_unproductive_case() => ChooseUnproductiveCaseQueries.UnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask Choose_default_and_unproductive_case() => ChooseUnproductiveCaseQueries.DefaultAndUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask Choose_only_unproductive_case() => ChooseUnproductiveCaseQueries.OnlyUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsSByte_of_integer() => AsNumberQueries.AsSByte_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt16_of_integer() => AsNumberQueries.AsInt16_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt32_of_integer() => AsNumberQueries.AsInt32_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt64_of_integer() => AsNumberQueries.AsInt64_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsSingle_of_integer() => AsNumberQueries.AsSingle_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsDouble_of_integer() => AsNumberQueries.AsDouble_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsBigInteger_of_integer() => AsNumberQueries.AsBigInteger_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsDecimal_of_integer() => AsNumberQueries.AsDecimal_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt32_of_double() => AsNumberQueries.AsInt32_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt32_of_numeric_string() => AsNumberQueries.AsInt32_of_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt64_of_date() => AsNumberQueries.AsInt64_of_date(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsSByte_overflow() => AsNumberQueries.AsSByte_overflow(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsSByte_of_negative_integer() => AsNumberQueries.AsSByte_of_negative_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsSByte_of_byte() => AsNumberQueries.AsSByte_of_byte(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt32_of_negative_double() => AsNumberQueries.AsInt32_of_negative_double(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsInt32_of_non_numeric_string() => AsNumberQueries.AsInt32_of_non_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();

        [Fact]
        public SettingsTask AsDecimal_of_double() => AsNumberQueries.AsDecimal_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<GroovyGremlinQuerySerializationTests38>();
    }
}
