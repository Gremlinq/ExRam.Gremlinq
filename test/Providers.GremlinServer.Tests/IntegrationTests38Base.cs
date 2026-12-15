using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Tests.Infrastructure;

namespace ExRam.Gremlinq.Providers.GremlinServer.Tests
{
    /// <summary>
    /// The facts of <see cref="QueryExecutionTestsBase"/> answering like <see cref="IntegrationTests38"/>: Gremlin Server 3.8.2, where a
    /// fact that answers differently than on 3.7 verifies against the snapshot of <see cref="IntegrationTests38"/>, the leaf that
    /// owns these answers, until the tasks of #2529 remove the difference. Every other fact answers like
    /// <see cref="IntegrationTests"/>.
    /// </summary>
    public abstract class IntegrationTests38Base : IntegrationTestsBase
    {
        protected IntegrationTests38Base(GremlinqFixture fixture, GremlinQueryVerifier verifier) : base(fixture, verifier)
        {
        }

        // 3.8's dateDiff() returns milliseconds instead of seconds. Gremlinq does not make up for it, so these
        // overrides stay: https://tinkerpop.apache.org/docs/3.8.0/upgrade/#datediff-step-returns-milliseconds
        public override SettingsTask DateDiff_constant() => base.DateDiff_constant().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask DateDiff_constant_through_extension() => base.DateDiff_constant_through_extension().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask DateDiff_traversal() => base.DateDiff_traversal().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask DateDiff_traversal_through_extension() => base.DateDiff_traversal_through_extension().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // 3.8's default date type is OffsetDateTime, so Gremlinq sends one to a server from 3.8 on:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#new-default-datetime-type
        // Read as a string, a stored date is the server's text of the OffsetDateTime instead of milliseconds since the Unix epoch.
        public override SettingsTask Properties_typed_no_parameters() => base.Properties_typed_no_parameters().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask Properties_ValueMap_typed() => base.Properties_ValueMap_typed().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask Properties_Values_typed() => base.Properties_Values_typed().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // The same groups as on 3.7, in another order. Gremlinq keeps the order in which the server sends the map of
        // group(), and the server's order changes once the stored dates are OffsetDateTime.
        public override SettingsTask Group() => base.Group().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        public override SettingsTask Group_with_key_identity() => base.Group_with_key_identity().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // 3.8's asString() rejects a null instead of passing it on. Gremlinq does not make up for it, so this
        // override stays: https://tinkerpop.apache.org/docs/3.8.0/upgrade/#asstring-no-longer-allow-nulls
        public override SettingsTask Concat_strings_to_null() => base.Concat_strings_to_null().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // 3.7's choose() fails on a traverser for which the choice traversal yields nothing. 3.8 passes it through, and
        // Gremlinq fails on it with option(unproductive, fail(…)) instead, so this fact fails with another error than on 3.7:
        // https://tinkerpop.apache.org/docs/3.8.0/upgrade/#choose-semantics
        public override SettingsTask Choose_unproductive() => base.Choose_unproductive().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // These facts exist only from 3.8 on; their queries are in ChooseUnproductiveCaseQueries.
        [Fact]
        public virtual SettingsTask Choose_unproductive_case() => ChooseUnproductiveCaseQueries.UnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask Choose_default_and_unproductive_case() => ChooseUnproductiveCaseQueries.DefaultAndUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask Choose_only_unproductive_case() => ChooseUnproductiveCaseQueries.OnlyUnproductiveCase(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        // These facts exist only from 3.8 on, where asNumber() is known; their queries are in AsNumberQueries.
        [Fact]
        public virtual SettingsTask AsSByte_of_integer() => AsNumberQueries.AsSByte_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt16_of_integer() => AsNumberQueries.AsInt16_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_integer() => AsNumberQueries.AsInt32_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt64_of_integer() => AsNumberQueries.AsInt64_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsSingle_of_integer() => AsNumberQueries.AsSingle_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsDouble_of_integer() => AsNumberQueries.AsDouble_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsBigInteger_of_integer() => AsNumberQueries.AsBigInteger_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsDecimal_of_integer() => AsNumberQueries.AsDecimal_of_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_double() => AsNumberQueries.AsInt32_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_numeric_string() => AsNumberQueries.AsInt32_of_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt64_of_date() => AsNumberQueries.AsInt64_of_date(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_overflow() => AsNumberQueries.AsSByte_overflow(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_of_negative_integer() => AsNumberQueries.AsSByte_of_negative_integer(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsSByte_of_byte() => AsNumberQueries.AsSByte_of_byte(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_negative_double() => AsNumberQueries.AsInt32_of_negative_double(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsInt32_of_non_numeric_string() => AsNumberQueries.AsInt32_of_non_numeric_string(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();

        [Fact]
        public virtual SettingsTask AsDecimal_of_double() => AsNumberQueries.AsDecimal_of_double(_g).Verify().UseSnapshotDirectoryAndNameOf<IntegrationTests38>();
    }
}
