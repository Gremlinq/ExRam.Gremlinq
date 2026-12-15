using CommunityToolkit.HighPerformance.Buffers;

using ExRam.Gremlinq.Core;

using Gremlin.Net.Driver.Messages;
using Gremlin.Net.Structure.IO.GraphSON;

using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

using static ExRam.Gremlinq.Core.Transformation.ConverterFactory;

namespace ExRam.Gremlinq.Providers.Core
{
    /// <summary>
    /// Provides extension methods for <see cref="IGremlinQueryEnvironment"/> related to provider support.
    /// </summary>
    public static class GremlinQueryEnvironmentExtensions
    {
        private static readonly byte[] GraphSon2Header = GetHeader("application/vnd.gremlin-v2.0+json");
        private static readonly byte[] GraphSon3Header = GetHeader("application/vnd.gremlin-v3.0+json");

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            MaxDepth = 128
        };

        /// <summary>
        /// Adds GraphSON v2 and v3 binary serialization/deserialization support to the environment.
        /// </summary>
        /// <param name="environment">The query environment to configure.</param>
        public static IGremlinQueryEnvironment AddGraphSonBinarySupport(this IGremlinQueryEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);

            return environment
                .AddGraphSonBinarySupport(new TinkerPop37GraphSon2Writer(), new TinkerPop38GraphSon2Writer(), GraphSon2Header, owner => new GraphSon2BinaryMessage(owner))
                .AddGraphSonBinarySupport(new TinkerPop37GraphSon3Writer(), new TinkerPop38GraphSon3Writer(), GraphSon3Header, owner => new GraphSon3BinaryMessage(owner));
        }

        private static byte[] GetHeader(string mimeType) => mimeType.Length <= 255
            ? Encoding.UTF8.GetBytes($"{(char)mimeType.Length}{mimeType}")
            : throw new ArgumentException();

        // A server is written to in the forms of the lowest version of its compatibility range.
        private static IGremlinQueryEnvironment AddGraphSonBinarySupport<TBinaryMessage>(this IGremlinQueryEnvironment environment, GraphSONWriter tinkerPop37Writer, GraphSONWriter tinkerPop38Writer, byte[] header, Func<IMemoryOwner<byte>, TBinaryMessage> bufferFactory)
            where TBinaryMessage : struct, IMemoryOwner<byte> => environment
                .ConfigureSerializer(serializer => serializer
                    .Add(Create<RequestMessage, TBinaryMessage>((message, env, _, _) =>
                    {
                        var writer = env.ServerCompatibilityRange.LowestIsAtLeast(TinkerPopVersions.V3_8_0)
                            ? tinkerPop38Writer
                            : tinkerPop37Writer;

                        var bufferWriter = new ArrayPoolBufferWriter<byte>();

                        try
                        {
                            bufferWriter.Write(header.AsSpan());

                            using (var jsonWriter = new Utf8JsonWriter(bufferWriter))
                            {
                                JsonSerializer.Serialize(jsonWriter, (object)writer.ToDict(message), JsonOptions);
                            }
                        }
                        catch
                        {
                            using (bufferWriter)
                            {
                                throw;
                            }
                        }

                        return bufferFactory(bufferWriter);
                    })))
                .ConfigureDeserializer(deserializer => deserializer
                    .Add(Create<IMemoryOwner<byte>, TBinaryMessage>((owner, _, _, _) => bufferFactory(owner))));
    }
}
