using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Tests.Infrastructure;

namespace ExRam.Gremlinq.Providers.GremlinServer.Tests
{
    /// <summary>
    /// The facts of <see cref="QueryExecutionTestsBase"/> serialized to bytecode by the Gremlin Server provider for TinkerPop 3.8.2 only,
    /// answering like <see cref="SerializationTests38"/>: a fact whose query TinkerPop 3.8 needs in another form verifies against the
    /// snapshot of <see cref="SerializationTests38"/>, the leaf that owns them; every other fact answers like <see cref="SerializationTests"/>.
    /// </summary>
    public abstract class SerializationTests38Base : SerializationTestsBase
    {
        protected SerializationTests38Base(GremlinqFixture fixture, GremlinQueryVerifier verifier) : base(fixture, verifier)
        {
        }

        // 3.8 renamed none() to discard():
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#none-and-discard
        public override SettingsTask And_discard() => base.And_discard().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask And_discard_with_sideEffect() => base.And_discard_with_sideEffect().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Discard() => base.Discard().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Discard_Discard() => base.Discard_Discard().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Or_discard_with_sideEffect() => base.Or_discard_with_sideEffect().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Project2_guarded() => base.Project2_guarded().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Project3_Select2_unguarded() => base.Project3_Select2_unguarded().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Project3_unguarded() => base.Project3_unguarded().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Project4_unguarded() => base.Project4_unguarded().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_constant_bool_false() => base.Where_constant_bool_false().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_constant_bool_field_false() => base.Where_constant_bool_field_false().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_discard_traversal() => base.Where_discard_traversal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_empty_array_intersects_property_array() => base.Where_empty_array_intersects_property_array().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_or_dead_traversal() => base.Where_or_dead_traversal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_or_discard_traversal() => base.Where_or_discard_traversal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_array_intersects_empty_array() => base.Where_property_array_intersects_empty_array().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_compared_to_string_always_false() => base.Where_property_compared_to_string_always_false().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false() => base.Where_property_comparison_to_string_always_false().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_2() => base.Where_property_comparison_to_string_always_false_2().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_3() => base.Where_property_comparison_to_string_always_false_3().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_comparison_to_string_always_false_4() => base.Where_property_comparison_to_string_always_false_4().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_is_contained_in_empty_enumerable() => base.Where_property_is_contained_in_empty_enumerable().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_variable_bool_property_false() => base.Where_variable_bool_property_false().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // 3.8 removed has(key, traversal). The server still accepts it, but the traversal never matches:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#removal-of-has-key-traversal
        public override SettingsTask StepLabel_of_array_contains_element() => base.StepLabel_of_array_contains_element().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask StepLabel_of_array_contains_element_graphson() => base.StepLabel_of_array_contains_element_graphson().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask StepLabel_of_object_array_contains_element() => base.StepLabel_of_object_array_contains_element().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_array_contains_stepLabel() => base.Where_property_array_contains_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_array_intersects_stepLabel1() => base.Where_property_array_intersects_stepLabel1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_array_intersects_stepLabel2() => base.Where_property_array_intersects_stepLabel2().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_equals_stepLabel() => base.Where_property_equals_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_is_greater_than_or_equal_stepLabel() => base.Where_property_is_greater_than_or_equal_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_is_greater_than_stepLabel() => base.Where_property_is_greater_than_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_is_lower_than_or_equal_stepLabel() => base.Where_property_is_lower_than_or_equal_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_is_lower_than_stepLabel() => base.Where_property_is_lower_than_stepLabel().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Where_property_traversal() => base.Where_property_traversal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // 3.8 removed aggregate(local, x), the server knows no such method. local(aggregate(x)) takes its place:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#removal-of-aggregate-with-scope-and-store
        public override SettingsTask Aggregate_Local() => base.Aggregate_Local().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Aggregate_Local_with_existing_step() => base.Aggregate_Local_with_existing_step().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // 3.8's choose() passes unmatched and unproductive traversers through, where 3.7 filters the unmatched ones and fails
        // on the unproductive ones. option(none, discard()) without a default filters the unmatched ones and
        // option(unproductive, fail(…)) fails on the unproductive ones:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#choose-semantics
        public override SettingsTask Choose_one_case() => base.Choose_one_case().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Choose_only_default_case() => base.Choose_only_default_case().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Choose_two_cases() => base.Choose_two_cases().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Choose_two_cases_default() => base.Choose_two_cases_default().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Choose_unproductive() => base.Choose_unproductive().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // These facts exist only from 3.8 on; their queries are in ChooseUnproductiveCaseQueries.
        [Fact]
        public virtual SettingsTask Choose_unproductive_case() => ChooseUnproductiveCaseQueries.UnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask Choose_default_and_unproductive_case() => ChooseUnproductiveCaseQueries.DefaultAndUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask Choose_only_unproductive_case() => ChooseUnproductiveCaseQueries.OnlyUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // These facts exist only from 3.8 on, where asNumber() is known; their queries are in AsNumberQueries.
        [Fact]
        public virtual SettingsTask AsSByte_of_integer() => AsNumberQueries.AsSByte_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt16_of_integer() => AsNumberQueries.AsInt16_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_integer() => AsNumberQueries.AsInt32_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt64_of_integer() => AsNumberQueries.AsInt64_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsSingle_of_integer() => AsNumberQueries.AsSingle_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsDouble_of_integer() => AsNumberQueries.AsDouble_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsBigInteger_of_integer() => AsNumberQueries.AsBigInteger_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsDecimal_of_integer() => AsNumberQueries.AsDecimal_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_double() => AsNumberQueries.AsInt32_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_numeric_string() => AsNumberQueries.AsInt32_of_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt64_of_date() => AsNumberQueries.AsInt64_of_date(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_overflow() => AsNumberQueries.AsSByte_overflow(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_of_negative_integer() => AsNumberQueries.AsSByte_of_negative_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_of_byte() => AsNumberQueries.AsSByte_of_byte(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_negative_double() => AsNumberQueries.AsInt32_of_negative_double(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_non_numeric_string() => AsNumberQueries.AsInt32_of_non_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        [Fact]
        public virtual SettingsTask AsDecimal_of_double() => AsNumberQueries.AsDecimal_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        // 3.8's limit(local, 1), tail(local, 1) and range(local, n, n + 1) return their single result in a list, as the workaround
        // map(unfold().limit(1).fold()) and its like do on 3.7. The plain step takes the workaround's place:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#consistent-output-for-range-limit-tail
        public override SettingsTask Inject_Limit0_Fold_LimitLocal_1() => base.Inject_Limit0_Fold_LimitLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit0_Fold_RangeLocal_1() => base.Inject_Limit0_Fold_RangeLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit0_Fold_TailLocal_1() => base.Inject_Limit0_Fold_TailLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit1_Fold_LimitLocal_1() => base.Inject_Limit1_Fold_LimitLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit1_Fold_RangeLocal_1() => base.Inject_Limit1_Fold_RangeLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit1_Fold_TailLocal_1() => base.Inject_Limit1_Fold_TailLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit2_Fold_LimitLocal_1() => base.Inject_Limit2_Fold_LimitLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit2_Fold_RangeLocal_1() => base.Inject_Limit2_Fold_RangeLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask Inject_Limit2_Fold_TailLocal_1() => base.Inject_Limit2_Fold_TailLocal_1().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask LimitLocal() => base.LimitLocal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();

        public override SettingsTask TailLocal() => base.TailLocal().UseSnapshotDirectoryAndNameOf<SerializationTests38>();
    }
}
