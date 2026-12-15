namespace ExRam.Gremlinq.Tests.Infrastructure.GraphSon.Entities
{
    public class ClassWithInitializedStringMember
    {
        public string? Name { get; set; }

        public string? Initialized { get; set; } = "initial";
    }
}
