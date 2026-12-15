using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core.Steps
{
    /// <summary>Represents the Gremlin <c>asNumber()</c> step that converts the traverser to the number type of a <see cref="Gremlin.Net.Process.Traversal.GType"/>. The step needs TinkerPop 3.8 or higher.</summary>
    /// <seealso href="https://tinkerpop.apache.org/docs/3.8.0/reference/#asNumber-step">Reference Documentation - AsNumber Step</seealso>
    public sealed class AsNumberStep : Step
    {
        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.BYTE</c>, a <see cref="sbyte"/>.</summary>
        public static readonly AsNumberStep SByte = new(GType.Byte);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.SHORT</c>, a <see cref="short"/>.</summary>
        public static readonly AsNumberStep Int16 = new(GType.Short);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.INT</c>, an <see cref="int"/>.</summary>
        public static readonly AsNumberStep Int32 = new(GType.Int);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.LONG</c>, a <see cref="long"/>.</summary>
        public static readonly AsNumberStep Int64 = new(GType.Long);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.FLOAT</c>, a <see cref="float"/>.</summary>
        public static readonly AsNumberStep Single = new(GType.Float);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.DOUBLE</c>, a <see cref="double"/>.</summary>
        public static readonly AsNumberStep Double = new(GType.Double);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.BIGINT</c>, a <see cref="System.Numerics.BigInteger"/>.</summary>
        public static readonly AsNumberStep BigInteger = new(GType.BigInt);

        /// <summary>Gets the instance of <see cref="AsNumberStep"/> that converts to <c>GType.BIGDECIMAL</c>, a <see cref="decimal"/>.</summary>
        public static readonly AsNumberStep Decimal = new(GType.BigDecimal);

        private AsNumberStep(GType gType)
        {
            GType = gType;
        }

        /// <summary>Gets the <see cref="Gremlin.Net.Process.Traversal.GType"/> of the number type the step converts to.</summary>
        public GType GType { get; }
    }
}
