ExRam.Gremlinq 14.3.0 is out. It's an object-graph-mapper for Apache TinkerPop Gremlin databases: you write strongly-typed C#, it emits Gremlin, and the results come back as your own types. Works against Cosmos DB, Neptune, JanusGraph and Gremlin Server.

New in this release: choose the log level of a failed query, so a rejection you expect and handle stops showing up as an error:

```csharp
var g = GremlinQuerySource.g
    .ConfigureEnvironment(env => env
        .ConfigureOptions(options => options
            .SetValue(GremlinqOption.QueryFailureLogLevel, LogLevel.Warning)));
```

Also in 14.3.0:
⚙️ The same from appsettings: `Gremlinq:QueryLogging:FailureLogLevel`
🧹 A query you cancel through its `CancellationToken` is logged as cancelled, not as an error

https://github.com/Gremlinq/ExRam.Gremlinq/releases/tag/14.3.0
