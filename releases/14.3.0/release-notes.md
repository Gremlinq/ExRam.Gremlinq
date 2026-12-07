## Features

- A failed query is logged at a configurable level instead of always at `Error`, so a `fail()` the application expects and handles no longer shows up as an error. The new option `GremlinqOption.QueryFailureLogLevel` defaults to `Error`, so nothing changes without configuration; `Core.AspNet` binds it from `Gremlinq:QueryLogging:FailureLogLevel`. ([#2614](https://github.com/Gremlinq/ExRam.Gremlinq/pull/2614))

## Fixes

- A query that ends because the `CancellationToken` of its enumeration was cancelled is no longer logged as an error. It is logged as `Execution of Gremlin query {executionId} was cancelled.` at `GremlinqOption.QueryLogLogLevel`, the level the start of the query is logged at (`Debug` by default). ([#2612](https://github.com/Gremlinq/ExRam.Gremlinq/pull/2612))

**Full changelog**: https://github.com/Gremlinq/ExRam.Gremlinq/compare/14.2.1...14.3.0
