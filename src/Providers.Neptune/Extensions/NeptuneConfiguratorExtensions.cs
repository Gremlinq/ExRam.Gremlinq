using ExRam.Gremlinq.Core;
using ExRam.Gremlinq.Core.ExpressionParsing;
using ExRam.Gremlinq.Providers.Core;

using Gremlin.Net.Process.Traversal;

namespace ExRam.Gremlinq.Providers.Neptune
{
    /// <summary>
    /// Provides extension methods for <see cref="INeptuneConfigurator"/> and provider configurators.
    /// </summary>
    public static class NeptuneConfiguratorExtensions
    {
        private static readonly VersionRange TinkerPop37Compatibility = VersionRange.From(TinkerPopVersions.V3_7_1, TinkerPopVersions.V3_7_1);
        private static readonly VersionRange TinkerPop38Compatibility = VersionRange.From(TinkerPopVersions.V3_8_0, TinkerPopVersions.V3_8_1);

        private sealed class ElasticSearchAwareNeptuneConfigurator : INeptuneConfigurator
        {
            private sealed class ElasticSearchAwarePFactory : IPFactory
            {
                private readonly NeptuneElasticSearchIndexConfiguration _indexConfiguration;

                public ElasticSearchAwarePFactory(NeptuneElasticSearchIndexConfiguration indexConfiguration)
                {
                    _indexConfiguration = indexConfiguration;
                }

                public P? TryGetP(ExpressionSemantics semantics, object? value, IGremlinQueryEnvironment environment)
                {
                    if (value is string {Length: > 0} str && semantics is StringExpressionSemantics {Comparison: StringComparison.OrdinalIgnoreCase} stringExpressionSemantics)
                    {
                        switch (_indexConfiguration)
                        {
                            case NeptuneElasticSearchIndexConfiguration.Standard:
                            {
                                if (!str.Any(char.IsWhiteSpace)) //Can't do better. Insight welcome.
                                {
                                    switch (stringExpressionSemantics)
                                    {
                                        // This will only work for property values that don't contain e.g. whitespace
                                        // and would be tokenized as a complete string. As it is, a vertex property
                                        // with value "John Doe" would match a query "StartsWith('Doe') which is
                                        // not really what's expected. So we can't do better than a case-insensitive
                                        // "Contains(..)"
                                        case HasInfixExpressionSemantics:
                                            return new P("eq", $"Neptune#fts *{value}*");
                                    }
                                }

                                break;
                            }
                            case NeptuneElasticSearchIndexConfiguration.LowercaseKeyword:
                            {
                                str = str
                                    .Replace(" ", @"\ ");

                                switch (stringExpressionSemantics)
                                {
                                    case StartsWithExpressionSemantics:
                                        return new P("eq", $"Neptune#fts {str}*");
                                    case EndsWithExpressionSemantics:
                                        return new P("eq", $"Neptune#fts *{str}");
                                    case HasInfixExpressionSemantics:
                                        return new P("eq", $"Neptune#fts *{str}*");
                                }

                                break;
                            }
                        }
                    }

                    return null;
                }
            }

            private readonly Uri _elasticSearchEndPoint;
            private readonly INeptuneConfigurator _baseConfigurator;
            private readonly NeptuneElasticSearchIndexConfiguration _indexConfiguration;

            public ElasticSearchAwareNeptuneConfigurator(INeptuneConfigurator baseConfigurator, Uri elasticSearchEndPoint, NeptuneElasticSearchIndexConfiguration indexConfiguration)
            {
                _baseConfigurator = baseConfigurator;
                _indexConfiguration = indexConfiguration;
                _elasticSearchEndPoint = elasticSearchEndPoint;
            }

            public IGremlinQuerySource Transform(IGremlinQuerySource source) => _baseConfigurator
                .Transform(source)
                .WithSideEffect("Neptune#fts.endpoint", _elasticSearchEndPoint.OriginalString)
                .WithSideEffect("Neptune#fts.queryType", "query_string")
                .ConfigureEnvironment(env => env
                    .ConfigureOptions(options => options
                        .ConfigureValue(
                            PFactory.PFactoryOption,
                            factory => factory.Override(new ElasticSearchAwarePFactory(_indexConfiguration)))));

            public INeptuneConfigurator ConfigureClientFactory(Func<IPoolGremlinqClientFactory<IWebSocketGremlinqClientFactory>, IPoolGremlinqClientFactory<IWebSocketGremlinqClientFactory>> transformation) => new ElasticSearchAwareNeptuneConfigurator(
                _baseConfigurator.ConfigureClientFactory(transformation),
                _elasticSearchEndPoint,
                _indexConfiguration);

            public INeptuneConfigurator ConfigureQuerySource(Func<IGremlinQuerySource, IGremlinQuerySource> transformation) => new ElasticSearchAwareNeptuneConfigurator(
                _baseConfigurator.ConfigureQuerySource(transformation),
                _elasticSearchEndPoint,
                _indexConfiguration);
        }

        /// <summary>
        /// Configures the provider to use AWS IAM authentication by building a signer from a disabled state.
        /// </summary>
        /// <typeparam name="TConfigurator">The concrete configurator type.</typeparam>
        /// <param name="configurator">The configurator to configure.</param>
        /// <param name="builderTransformation">A function that configures the AWS signer.</param>
        public static TConfigurator UseIAMAuthentication<TConfigurator>(this TConfigurator configurator, Func<IDisabledAWSSigner, IAWSSigner> builderTransformation)
            where TConfigurator : IProviderConfigurator<TConfigurator, IPoolGremlinqClientFactory<IWebSocketGremlinqClientFactory>>
        {
            ArgumentNullException.ThrowIfNull(builderTransformation);

            return configurator
                .UseIAMAuthentication(builderTransformation(AWSSigner.Disabled));
        }

        /// <summary>
        /// Configures the provider to use AWS IAM authentication with the specified signer.
        /// </summary>
        /// <typeparam name="TConfigurator">The concrete configurator type.</typeparam>
        /// <param name="configurator">The configurator to configure.</param>
        /// <param name="signer">The AWS signer to use for authentication.</param>
        public static TConfigurator UseIAMAuthentication<TConfigurator>(this TConfigurator configurator, IAWSSigner signer)
            where TConfigurator : IProviderConfigurator<TConfigurator, IPoolGremlinqClientFactory<IWebSocketGremlinqClientFactory>>
        {
            ArgumentNullException.ThrowIfNull(signer);

            return configurator
                .ConfigureClientFactory(factory => factory
                    .ConfigureBaseFactory(factory => factory
                        .ConfigureClientWebSocketFactory(factory => () =>
                        {
                            var client = factory();

                            foreach (var kvp in signer.GetIAMHeaders())
                            {
                                client.Options.SetRequestHeader(kvp.Key, kvp.Value);
                            }

                            return client;
                        })));
        }

        /// <summary>
        /// Configures the Neptune provider to use ElasticSearch for full-text search queries.
        /// </summary>
        /// <param name="configurator">The configurator to configure.</param>
        /// <param name="elasticSearchEndPoint">The URI of the ElasticSearch endpoint.</param>
        /// <param name="indexConfiguration">The ElasticSearch index configuration to use.</param>
        public static INeptuneConfigurator UseElasticSearch(this INeptuneConfigurator configurator, Uri elasticSearchEndPoint, NeptuneElasticSearchIndexConfiguration indexConfiguration = NeptuneElasticSearchIndexConfiguration.Standard)
        {
            ArgumentNullException.ThrowIfNull(configurator);
            ArgumentNullException.ThrowIfNull(elasticSearchEndPoint);

            return new ElasticSearchAwareNeptuneConfigurator(
                configurator,
                elasticSearchEndPoint,
                indexConfiguration);
        }

        /// <summary>
        /// Sets the range of TinkerPop versions by which Gremlinq talks to the server (<see cref="IGremlinQueryEnvironment.ServerCompatibilityRange"/>)
        /// to the one AWS documents in its <see href="https://docs.aws.amazon.com/neptune/latest/userguide/engine-releases.html">engine
        /// release notes</see> for the line of <paramref name="engineVersion"/>: TinkerPop 3.7.1 for the engines from 1.3.2.0 up to 1.4.x,
        /// and TinkerPop 3.8.0 to 3.8.1 for 1.5.x. Only the major and minor version of the engine select the line, except that a 1.3 engine
        /// must be at least 1.3.2. Without this call, Neptune keeps the default range. Of this call and
        /// <see cref="GremlinqConfiguratorExtensions.ConfigureServerCompatibilityRange{TConfigurator}(TConfigurator, Func{VersionRange, VersionRange})"/>, the one called last wins.
        /// </summary>
        /// <param name="configurator">The configurator to configure.</param>
        /// <param name="engineVersion">The version of the Neptune engine, e.g. <see cref="NeptuneEngineVersions.V1_4_8_1"/>.</param>
        /// <exception cref="ArgumentNullException"><paramref name="configurator"/> or <paramref name="engineVersion"/> is <see langword="null"/>.</exception>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="engineVersion"/> is older than 1.3.2.0 or belongs to a line newer than 1.5.</exception>
        public static INeptuneConfigurator WithEngineVersion(this INeptuneConfigurator configurator, Version engineVersion)
        {
            ArgumentNullException.ThrowIfNull(configurator);
            ArgumentNullException.ThrowIfNull(engineVersion);

            var compatibility = (engineVersion.Major, engineVersion.Minor) switch
            {
                (1, 3) when engineVersion.Build >= 2 => TinkerPop37Compatibility,
                (1, 4) => TinkerPop37Compatibility,
                (1, 5) => TinkerPop38Compatibility,
                _ => throw new ArgumentOutOfRangeException(nameof(engineVersion), engineVersion, "Only the TinkerPop versions of the Neptune engines from 1.3.2.0 up to 1.5.x are known.")
            };

            return configurator
                .ConfigureServerCompatibilityRange(_ => compatibility);
        }
    }
}
