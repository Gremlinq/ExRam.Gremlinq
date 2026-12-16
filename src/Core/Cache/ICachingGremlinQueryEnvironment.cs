using System.Collections.Frozen;
using System.Reflection;
using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Projections;
using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Core
{
    internal interface ICachingGremlinQueryEnvironment : IGremlinQueryEnvironment
    {
        MemberMetadata GetMetadata(MemberInfo member);
        (PropertyInfo propertyInfo, MemberMetadata metadata)[] GetSerializationData(Type type);
        Instruction[] GetOrAddProjectionInstructions(Projection projection, Func<Projection, IGremlinQueryEnvironment, Instruction[]> factory);

        FrozenSet<Type> ModelTypes { get; }

        FrozenSet<Type> FrozenNativeTypes { get; }
    }
}
