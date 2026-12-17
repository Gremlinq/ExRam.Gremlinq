using BenchmarkDotNet.Attributes;
using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Core.Models;
using ExRam.Gremlinq.Core.Serialization;
using ExRam.Gremlinq.Tests.Entities;

using Gremlin.Net.Driver.Messages;
using Gremlin.Net.Process.Traversal;

using static ExRam.Gremlinq.Core.GremlinQuerySource;

namespace ExRam.Gremlinq.Benchmarks
{
    // Serialization of a built query to Bytecode, RequestMessage and Groovy. Every benchmark but the
    // last serializes the same query instance again and again, as a cached query is.
    [MemoryDiagnoser]
    public class SerializationBenchmarks
    {
        private IGremlinQuerySource _g = null!;
        private IGremlinQueryBase _v = null!;
        private IGremlinQueryBase _vTyped = null!;
        private IGremlinQueryBase _vTypedWithoutProjection = null!;
        private IGremlinQueryBase _whereOne = null!;
        private IGremlinQueryBase _whereTwo = null!;
        private IGremlinQueryBase _addV = null!;
        private IGremlinQueryBase _project = null!;
        private IGremlinQueryBase _subTraversal = null!;
        private IGremlinQueryBase _deepProjection = null!;
        private IGremlinQueryEnvironment _environment = null!;
        private IGremlinQueryEnvironment _environmentWithoutProjection = null!;

        [GlobalSetup]
        public void Setup()
        {
            _g = g
                .ConfigureEnvironment(env => env
                    .UseModel(GraphModel.FromBaseTypes<Vertex, Edge>()));

            _environment = _g.AsAdmin().Environment;

            var gWithoutProjection = _g
                .ConfigureEnvironment(env => env
                    .ConfigureOptions(options => options
                        .SetValue(GremlinqOption.VertexProjectionSteps, Traversal.Empty)
                        .SetValue(GremlinqOption.VertexProjectionWithoutMetaPropertiesSteps, Traversal.Empty)));

            _environmentWithoutProjection = gWithoutProjection.AsAdmin().Environment;
            _vTypedWithoutProjection = gWithoutProjection.V<RichVertex>();

            _v = _g.V();
            _vTyped = _g.V<RichVertex>();
            _whereOne = _g.V<RichVertex>().Where(x => x.Age == 25);
            _whereTwo = _g.V<RichVertex>().Where(x => x.Age == 25 && x.Name!.Value == "Alice");
            _addV = _g.AddV(new RichVertex { Age = 30, RegistrationDate = DateTimeOffset.UtcNow, Enum = SomeEnum.Zero });
            _project = _g.V<RichVertex>()
                .Project(__ => __.ToTuple()
                    .By(__ => __.Id())
                    .By(__ => __.Label())
                    .By(__ => __.Values(x => x.Age)));
            _subTraversal = _g.V<RichVertex>().Where(__ => __.Out<RichEdge>());
            _deepProjection = DeepProjection(_g);
        }

        [Benchmark]
        public Bytecode V_to_bytecode() => Serialize<Bytecode>(_v);

        [Benchmark]
        public Bytecode V_typed_to_bytecode() => Serialize<Bytecode>(_vTyped);

        // The same query with the vertex projection turned off, for the projection's share.
        [Benchmark]
        public Bytecode V_typed_without_projection_to_bytecode() => _environmentWithoutProjection.Serializer
            .TransformTo<Bytecode>()
            .From(_vTypedWithoutProjection, _environmentWithoutProjection);

        [Benchmark]
        public Bytecode Where_one_to_bytecode() => Serialize<Bytecode>(_whereOne);

        [Benchmark]
        public Bytecode Where_two_to_bytecode() => Serialize<Bytecode>(_whereTwo);

        [Benchmark]
        public Bytecode AddV_to_bytecode() => Serialize<Bytecode>(_addV);

        [Benchmark]
        public Bytecode Project_to_bytecode() => Serialize<Bytecode>(_project);

        [Benchmark]
        public Bytecode Sub_traversal_to_bytecode() => Serialize<Bytecode>(_subTraversal);

        // A projection that nests tuples, arrays and groups, whose steps outnumber those of the query.
        [Benchmark]
        public Bytecode Deep_projection_to_bytecode() => Serialize<Bytecode>(_deepProjection);

        [Benchmark]
        public RequestMessage Where_one_to_request_message() => Serialize<RequestMessage>(_whereOne);

        [Benchmark]
        public GroovyGremlinScript Where_one_to_groovy() => Serialize<GroovyGremlinScript>(_whereOne);

        // Builds the query first, so that its first serialization is measured along with the build.
        [Benchmark]
        public Bytecode Build_and_serialize_where_one_to_bytecode() => Serialize<Bytecode>(_g.V<RichVertex>().Where(x => x.Age == 25));

        // Builds the query with the deep projection first, so that a projection built apart from an
        // equal one is measured along with the build.
        [Benchmark]
        public Bytecode Build_and_serialize_deep_projection_to_bytecode() => Serialize<Bytecode>(DeepProjection(_g));

        private static IGremlinQueryBase DeepProjection(IGremlinQuerySource g) => g
            .V<RichVertex>()
            .Project(_ => _
                .ToDynamic()
                .By("vertices", __ => __.Out().Fold())
                .By("groups", __ => __
                    .Out()
                    .Group(___ => ___
                        .ByKey(____ => ____.Label())
                        .ByValue(____ => ____.OutE().Fold())))
                .By("nested", __ => __
                    .Project(___ => ___
                        .ToDynamic()
                        .By("first", ____ => ____
                            .Project(_____ => _____
                                .ToDynamic()
                                .By("out", ______ => ______.Out())
                                .By("id", ______ => ______.Id())))
                        .By("edges", ____ => ____.OutE().Fold()))));

        private TTarget Serialize<TTarget>(IGremlinQueryBase query) => _environment.Serializer
            .TransformTo<TTarget>()
            .From(query, _environment);
    }
}
