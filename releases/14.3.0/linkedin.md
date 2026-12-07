Your error logs should only show errors. With ExRam.Gremlinq 14.3.0, a query your application cancels or rejects on purpose no longer lands there.

ExRam.Gremlinq is the .NET library for Apache TinkerPop graph databases: you write ordinary strongly-typed C#, and it talks to Cosmos DB, Amazon Neptune, JanusGraph or Gremlin Server for you.

Until now, every query that ended early was reported as a failure, even when your code had asked for exactly that. Teams that cancel queries in their normal flow, or reject a change because a rule does not hold, got an error per query that looked just like a real outage. This release tells the two apart.

📌 Cancelled queries are logged quietly, not as errors
📌 You choose how loudly an expected rejection is logged, in code or in appsettings
🛠 If you change nothing, failures are still logged as errors

https://github.com/Gremlinq/ExRam.Gremlinq/releases/tag/14.3.0

#dotnet #csharp #graphdatabases #ApacheTinkerPop #observability
