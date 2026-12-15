using System.Numerics;

using ExRam.Gremlinq.Core;

namespace ExRam.Gremlinq.Tests.Infrastructure
{
    /// <summary>
    /// The queries of the facts on the <c>asNumber()</c> operators (<c>AsSByte()</c> … <c>AsDecimal()</c>), written once for the
    /// bases of the classes that run against TinkerPop 3.8. They exist only from 3.8 on: the operators throw for a server below 3.8,
    /// which does not know <c>asNumber()</c>, so they cannot be facts of <see cref="QueryExecutionTestsBase"/>.
    /// </summary>
    public static class AsNumberQueries
    {
        public static IGremlinQuery<sbyte> AsSByte_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsSByte();

        public static IGremlinQuery<short> AsInt16_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsInt16();

        public static IGremlinQuery<int> AsInt32_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsInt32();

        public static IGremlinQuery<long> AsInt64_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsInt64();

        public static IGremlinQuery<float> AsSingle_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsSingle();

        public static IGremlinQuery<double> AsDouble_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsDouble();

        public static IGremlinQuery<BigInteger> AsBigInteger_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsBigInteger();

        public static IGremlinQuery<decimal> AsDecimal_of_integer(IGremlinQuerySource g) => g
            .Inject(36)
            .AsDecimal();

        public static IGremlinQuery<int> AsInt32_of_double(IGremlinQuerySource g) => g
            .Inject(1.76d)
            .AsInt32();

        public static IGremlinQuery<int> AsInt32_of_numeric_string(IGremlinQuerySource g) => g
            .Inject("42")
            .AsInt32();

        public static IGremlinQuery<long> AsInt64_of_date(IGremlinQuerySource g) => g
            .Inject(new DateTimeOffset(2023, 8, 2, 0, 0, 0, TimeSpan.Zero))
            .AsInt64();

        public static IGremlinQuery<sbyte> AsSByte_overflow(IGremlinQuerySource g) => g
            .Inject(128)
            .AsSByte();

        public static IGremlinQuery<sbyte> AsSByte_of_negative_integer(IGremlinQuerySource g) => g
            .Inject(-56)
            .AsSByte();

        public static IGremlinQuery<sbyte> AsSByte_of_byte(IGremlinQuerySource g) => g
            .Inject((byte)200)
            .AsSByte();

        public static IGremlinQuery<int> AsInt32_of_negative_double(IGremlinQuerySource g) => g
            .Inject(-1.76d)
            .AsInt32();

        public static IGremlinQuery<int> AsInt32_of_non_numeric_string(IGremlinQuerySource g) => g
            .Inject("forty-two")
            .AsInt32();

        public static IGremlinQuery<decimal> AsDecimal_of_double(IGremlinQuerySource g) => g
            .Inject(1.76d)
            .AsDecimal();
    }
}
