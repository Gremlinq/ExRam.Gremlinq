# ExRam.Gremlinq - Agent Instructions

This file provides guidance for AI agents working with the ExRam.Gremlinq repository. It contains project-specific instructions that complement the general development guidelines.

## Repository Overview

ExRam.Gremlinq is a .NET object-graph-mapper (OGM) for Apache TinkerPop™ Gremlin-enabled graph databases. It translates strongly-typed C# LINQ-style queries into Gremlin bytecode/scripts and handles serialization/deserialization.

**Key Details:**
- **SDK:** .NET 10.0.400 (pinned in `global.json` with `rollForward: disable`)
- **Language:** C# 14.0 with nullable enabled, implicit usings, and `TreatWarningsAsErrors`
- **Solution file:** `ExRam.Gremlinq.slnx` (XML-based slnx format)
- **Versioning:** Nerdbank.GitVersioning (`version.json`)
- **Package management:** Central Package Management via `Directory.Packages.props` files in src/, test/, and analyzers/ directories

## Agent Skills

The skills live in **`.agents/skills/`** so that they are not tied to one agent tool.
Claude Code only ever scans `.claude/skills/`, so `.claude/skills` is committed as a
**symlink** pointing at `../.agents/skills`.

**A clone therefore needs `core.symlinks=true`.** Git only materialises a symlink when
that option is on; with `core.symlinks=false` — the default on Windows unless developer
mode or an elevated shell is used — it writes a plain text file containing the target path
instead. Claude Code then finds no skills at all, and says nothing about it. The same
happens to a working symlink whenever a `git checkout` touches the path.

If `ls .claude/skills/` fails with *Not a directory*, that is what happened:

```bash
git config core.symlinks true
rm .claude/skills && git checkout -- .claude/skills
```

There is no `CLAUDE.md`: Claude Code (v2.1.277 and later) reads `AGENTS.md` directly, as do
the other agent tools. Do not add one: as long as a `CLAUDE.md` exists in a directory or above
it, Claude Code reads that file instead of `AGENTS.md`.

## Build Instructions

Always build from the repo root using the slnx format:

```bash
# Debug build (net8.0;net9.0;net10.0)
dotnet build ExRam.Gremlinq.slnx

# Release build (the same frameworks)
dotnet build ExRam.Gremlinq.slnx -c Release
```

**Important Build Notes:**
- `TreatWarningsAsErrors` is enabled globally - all warnings must be resolved

## Testing Guidelines

### Running Tests

```bash
# Run specific test project
dotnet test --project test/Core.Tests/ExRam.Gremlinq.Core.Tests.csproj

# Run all tests (ignore exit code 8 for explicit tests)
dotnet test --solution ExRam.Gremlinq.slnx --ignore-exit-code 8
```

**Test Configuration:**
- Uses **xUnit v3** (`xunit.v3.mtp-v2`) with **Microsoft.Testing.Platform** runner
- Snapshot/verification testing uses **Verify.XunitV3** with **FluentAssertions**
- Test parallelization is disabled globally (`test/AssemblyInfo.cs`)
- All test projects ending in `Tests` are configured as executable (`OutputType=Exe`)

### Microsoft.Testing.Platform (MTP) Reporting

All test projects reference these MTP reporting extensions (wired up in `test/Directory.Build.props`; no code changes needed, they auto-register via `Microsoft.Testing.Platform.MSBuild`):

- `Microsoft.Testing.Extensions.TrxReport` — enable with `--report-trx`. TRX results stream to disk as the run progresses, so a hard crash still leaves a usable partial report.
- `Microsoft.Testing.Extensions.GitHubActionsReport` — enable with `--report-gh`. **Preview package (alpha-only version).** Only activates when `GITHUB_ACTIONS=true`, so it's a no-op for local `dotnet test` runs. Emits inline failure/skip annotations, per-assembly log groups, and a job summary on GitHub Actions.

`Microsoft.Testing.Extensions.TrxReport` and `GitHubActionsReport` themselves require `Microsoft.Testing.Platform` 2.3.3+, which NuGet resolves transitively without needing an explicit override in `test/Directory.Packages.props` (the version xunit.v3.mtp-v2 brings in is only a floor of 2.0.2). No stable xunit.v3.mtp-v2 release currently bumps that floor to 2.3.x on its own (only 4.0.0 prereleases do).

Report file names default to the deterministic `{asm}_{tfm}_{arch}` form (MTP 2.3.0+), so multi-targeted test projects (net8.0/net9.0/net10.0) don't overwrite each other's reports.

`.github/workflows/checkPullRequest.yml` passes `--report-trx --report-gh` on the test step.

### Snapshot Testing

When changing:

1. **Query serialization** or **public API surface**:
   - Run affected tests → creates `.received.txt`/`.received.cs` files
   - Review diffs and accept by renaming received files to verified files
   - Snapshot files are per-TFM when `UniqueForTargetFrameworkAndVersion()` is used

2. **Public API changes**:
   - Update corresponding `.verified.cs` files in `test/PublicApi.Tests`
   - Files follow naming pattern: `PublicApiTests.Core.DotNet10_0.verified.cs`
   - Run in Release mode to get modified snapshots for all target frameworks

3. **Test classes, verifiers, fixtures and snapshots** (`test/Tests.Infrastructure`,
   `test/Tests.Fixtures`):
   - A concrete test class ends in `Tests`, an abstract one in `TestsBase`: the base of `X` is
     `XBase`. A version is a suffix before `Base` (`IntegrationTests38`, `IntegrationTests38Base`,
     `SerializationTestsEngine15`). A class is named for what its project
     name does not say: the project names the provider, the class the variant
     (`ObjectQueryIntegrationTests38`, `PasswordSecuredIntegrationTests`).
   - `QueryExecutionTestsBase` holds the 669 facts every provider answers, `GraphsonSupportTestsBase`
     the GraphSON contract both JSON stacks read. A fact for every provider goes there; a fact of
     one feature goes to that feature's `…TestsBase`.
   - A test class takes a `GremlinqFixture` and a `GremlinQueryVerifier`. There are five verifiers:
     `ExecutingVerifier` and `ObjectQueryExecutingVerifier` (the result, the latter after
     `Cast<object>()`), `SerializingVerifier<T>`, `BinaryMessageSerializingVerifier<T>` and
     `DebugVerifier`. Settings are composed onto them, never inherited:
     `new ExecutingVerifier().WithSettings(task => task.ScrubLinesContaining("…"))`. A verifier of
     its own exists only where *what* is verified differs (`LoggingVerifier`,
     `MetaResponseExecutingVerifier`).
   - `query.Verify()` returns Verify's `SettingsTask`, after the verifier's settings, so a test can
     chain further settings onto it. The facts of `QueryExecutionTestsBase` and
     `GraphsonSupportTestsBase` return that `SettingsTask`, and an override chains its settings onto
     `base.Fact()`. xUnit awaits only `Task` and `ValueTask` and would pass a `SettingsTask` fact
     without verifying; `GremlinqTestRunner` awaits it instead, `GremlinqTestFramework` installs
     that runner, and `xUnit1028` is off for the test projects (`test/Directory.Build.props`).
   - A concrete class `X` that owns snapshots implements `ISourceFileNameProvider<X>`; its snapshots
     are named `X.<Fact>.verified.txt` and lie next to its file. A second class that answers like
     `X` never copies them: `X` is split into `XBase`, whose constructor applies
     `verifier.WithSnapshotsOf<X>()` and which holds **every** override of that answer set, and the
     leaf `X`, which declares the fixture and the verifier, and besides them only facts that no other
     environment runs (`IntegrationTests` keeps the facts on Newtonsoft.Json's converters and on
     the `…Async` methods). The second class derives from `XBase` with a fixture and a verifier of its
     own. Reading rule: *derives from `XBase` = answers like `X`*. The bases stack:
     `IntegrationTests38Base : IntegrationTestsBase` adds the overrides for Gremlin Server 3.8.2 and
     redirects them to `IntegrationTests38`, the leaf that owns those answers, with
     `base.Fact().UseSnapshotDirectoryAndNameOf<IntegrationTests38>()`.
     A fact that answers byte-identically to another owner's snapshot redirects there instead of
     keeping a copy (`ObjectQueryIntegrationTests38Base` redirects to `IntegrationTests38`). An
     override that holds for one leaf only (string ids, say) stays in that leaf, with a comment. A
     class with overrides that no other class reuses stays a plain leaf of `QueryExecutionTestsBase`
     and is split when the first reuser appears. An answer-set base is recognized by
     `WithSnapshotsOf<X>()` in its constructor; a `…TestsBase` without it (`QueryExecutionTestsBase`,
     `GraphsonSupportTestsBase`) only holds facts, and its leaves own their snapshots.
   - The owners in `test/Providers.GremlinServer.Tests` are `IntegrationTests` (3.7.7),
     `IntegrationTests38`, `ObjectQueryIntegrationTests`, `GroovyIntegrationTests`,
     `GroovyIntegrationTests38`, `IntegrationWithoutProjectionTests`,
     `TransactionIntegrationWithoutProjectionTests38` (3.8.2 with `TinkerTransactionGraph`),
     `SerializationTests` and `SerializationTests38`; `DebugTests`, `SerializationTests` and
     `RequestMessageSerializationTests` derive from the Core bases
     `DefaultDebugGremlinQuerySerializationTestsBase`, `BytecodeQuerySerializationTestsBase` and
     `RequestMessageSerializationTestsBase` and keep only the answers the provider serializes
     differently. A class that ignores the results
     (`StringIdIntegrationTests`, JanusGraph's `IntegrationTests`) verifies every fact against the
     one snapshot `Executes` through `UseSingleSnapshot("Executes")` and names the facts that fail
     in overrides with `UseMethodName(nameof(Fact))`.
   - `UseCanonicalComparer()` (`test/Tests.Infrastructure/Snapshots/`) compares the canonical forms
     of both texts: the order of array items and object members is ignored, and an exception
     document is compared as `EXCEPTION`. This is for another implementation of the same semantics,
     which may answer in another order where Gremlin defines none, and fail with an exception of
     its own. A single fact can chain it onto its base fact, where another graph lists the same
     items in another order (`TransactionIntegrationWithoutProjectionTests38Base`). Under it, the
     class overrides every fact whose query has an `order()` step and chains
     `.UseDefaultComparer()` onto the base fact, since sorting would hide the order:

     ```csharp
     public override SettingsTask Order_scalars() => base.Order_scalars().UseDefaultComparer();
     ```

   - A fixture that classes of several projects use lives in `test/Tests.Fixtures`; one that
     several classes of one project use lives in that project
     (`GroovyGremlinServerContainerFixture`, `LoggingGremlinServerContainerFixture`); one that a
     single class uses is nested in that class as `Fixture`. Only a sealed leaf declares a class
     fixture, since xUnit creates the fixture of every class in the chain. A provider fixture
     configures the provider in `ConfigureProvider` (container or address, compatibility range) and
     the JSON stack in `AddJsonSupport`, and changes the environment in `TransformQuerySource`;
     `GremlinServerContainerFixture(version, range)`, `NeptuneContainerFixture(server, engine)` and
     `PasswordSecuredGremlinServerContainerFixture(password)` take their variant through a protected
     constructor. `GremlinServerFixture` is the provider without a server, for the classes that only
     serialize; `GremlinServerContainerFixture` derives from it and adds the container.
   - A received file in another class's snapshot directory is never accepted: the snapshot belongs
     to that class.

### Code Coverage

Uses **Coverlet** (`coverlet.MTP`) with Microsoft.Testing.Platform runner:

```bash
# Generate local coverage report
dotnet test -c Release --solution ExRam.Gremlinq.slnx --coverlet --coverlet-output-format opencover --coverlet-include "[ExRam.Gremlinq.*]*"
```

Without an include filter, coverlet instruments every dependency that ships a PDB
(CommunityToolkit.HighPerformance, Verify, Testcontainers …). Codecov then maps their sources
onto files of the same name here: lines of CommunityToolkit's `SpanExtensions.cs` show up as
missed lines of `src/Core/Extensions/SpanExtensions.cs`. The PR workflow therefore includes
`ExRam.Gremlinq.*` only.

## CI / Pull Request Checks

The PR workflow (`.github/workflows/checkPullRequest.yml`) runs on `ubuntu-24.04` and `windows-2025`:

1. Checkout with submodules and full fetch depth
2. Setup .NET SDK from `global.json`
3. On Windows only: start CosmosDb Emulator with Gremlin support
4. Run tests in Release mode with coverage and MTP reporting (TRX, GitHub Actions annotations)
5. Upload coverage reports to Codecov

On CI, `IntegrationTestAttribute` leaves out the `ValidPlatform` trait on every target framework
but the last one in `TargetFrameworks` (the `LATEST_TARGET_FRAMEWORK` symbol of
`Tests.Infrastructure`), so integration tests run on net10.0 only; all other tests run on every
target framework. Locally, integration tests run on all of them. A new push to a pull request
cancels the check still running for it.

**Required Commands:**
```bash
dotnet test -c Release --solution ./ExRam.Gremlinq.slnx --coverlet --coverlet-output-format opencover --coverlet-include "[ExRam.Gremlinq.*]*" --ignore-exit-code 8 --report-trx --report-gh
```

`.github/workflows/checkPullRequestDescription.yml` runs a second, cheap check named
`check-description`. It rejects pull requests whose body is missing, or barely longer than
the title, after HTML comments, code blocks, markdown syntax, bare links and issue
references have been stripped. Bot authors and anything labelled `skip-changelog` are
exempt; nothing else is.

## Pull Request Workflow

The default branch is a release branch (`14.x`), not `main`, and it is protected: every
change arrives through a pull request, merges are rebase-only, commits must be signed, and
`enforce_admins` is on.

**Pull request descriptions are the source of the release notes.** The text above the
first `##` heading in a pull request body becomes that change's entry in
`releases/<version>/release-notes.md`, which becomes the GitHub release body, which
`.github/workflows/publishBlogPost.yml` copies verbatim into the blog on
docs.gremlinq.net. A missing description is a missing changelog entry, and no later step
can recover it.

Use the `open-pull-request` skill to open or repair a pull request. It covers the case
where the agent made the changes itself (write the description from the known intent) and
the case where it is looking at a cold branch (reconstruct it from the code, and ask
rather than guess). `.agents/skills/open-pull-request/references/description-style.md`
holds the structure and worked examples from this repository.

One reserved convention: **`skip-changelog`** as a label exempts a pull request from the
description check and keeps it out of the release notes. It is the right answer for CI
tweaks, dependency bumps and refactorings with no user visible effect -- better than
padding a chore up to the character threshold.

No pull request title has any effect on CI. Every pull request runs the full test matrix,
release preparation included.

## Release / Publishing Workflow

Use the `prepare-release` skill. It writes the texts first, then bumps the version and
creates the tag, and it pushes nothing. Its `references/workflow.md` covers what the tag and
the published release trigger, the secrets those workflows rely on, and what a failed run
looks like. Minor and major bumps are never made at release time; see
[For Public API Changes](#for-public-api-changes).

### Modifying `pushStable.yml`

`pushStable.yml` publishes to NuGet.org through **NuGet Trusted Publishing (OIDC)** instead
of a long-lived API key: the job exchanges a GitHub OIDC token for a one-hour NuGet.org key
via `NuGet/login`. Keep in mind:
- The workflow file name is part of the Trusted Publishing policy on nuget.org — renaming
  the file requires updating the policy.
- `id-token: write` permission must remain on the job/workflow for the OIDC exchange to work.
- The `NUGET_USER` repository secret holds the nuget.org account name the policy is scoped to.

## Architecture Patterns

Each provider follows a consistent pattern:
- Core project: `Providers.X`
- ASP.NET integration: `Providers.X.AspNet`
- Tests mirror this structure: `Providers.X.Tests` and `Providers.X.AspNet.Tests`

A `Providers.X.AspNet.Tests` fact proves that a configuration value arrives: it resolves
`IGremlinQuerySource` from a `ServiceCollection` with an in-memory `IConfiguration` and reads
the value from `AsAdmin().Environment` (`Options.GetValue(...)`, `ServerCompatibilityRange`),
or verifies the `Debug()` output of a query for values that end up in the query. Values of the
client factory (Uri, connection pool, authentication) cannot be read without a server.

Every provider's test classes derive from `QueryExecutionTestsBase` in `Tests.Infrastructure`, which
holds the 669 facts every provider answers; [Snapshot Testing](#snapshot-testing) names the bases
and the owners of the snapshots.

The facts of `QueryExecutionTestsBase` that name an element by its id take that id from
`GetId(long)`. Its default is the number itself. A test class for a provider with string ids
overrides `GetId` once, as `StringIdIntegrationTests` does. `AddV_with_user_supplied_ids` adds two
RichVertex and a RichEdge with the ids `GetId(1000)`, `GetId(1001)` and `GetId(1002)`; a fact that
names an existing element names one of these, since the ids the graph draws itself move whenever a
fact writes. The update facts update the RichVertex 1000 and its RichEdge 1002 only. Six Add* facts
sort right after it and seed what other facts ask for, with ids from `GetId(1003)` on:

- `AddV_with_user_supplied_ids_and_edges`: the SiblingVertex 1003 named MyCompany, the RichEdge 1004
  and the PropertyEdge 1005 from 1001 to it, the SimpleVertex 1006 with the EmptyEdge 1007 to 1000,
  and the SimpleVertices 1008 and 1009 with the EmptyEdges 1010 and 1011 between them, a cycle with
  no edge to any other vertex.
- `AddV_with_user_supplied_ids_and_meta_properties`: the RichVertex 1012 with two PhoneNumbers, one
  with the meta property MetaKey `MetaValue`, one with MetaKey 42 and MetaProperty 4711.
- `AddV_with_user_supplied_ids_and_overridden_name`: the SiblingVertex 1013 whose Name `some name`
  is stored as `n`.
- `AddV_with_user_supplied_ids_and_properties`: the RichVertex 1014 (Name Alice, Enum One, three
  PhoneNumbers) and 1015 (Name Alice, Enum Two), the RichEdge 1016 from 1014 to 1015 (From
  2020-04-06, To 2020-04-08), and the MetaPropertyVertex 1017 (Name and CountryCallingCode `+43`,
  Languages `de` and `en`) and 1018 (an empty CountryCallingCode).
- `AddV_with_user_supplied_ids_and_types`: the ScalarVertex 1019 with Enabled.
- `AddV_with_user_supplied_ids_and_types_outside_model`: the VertexWithStringId 1020, in the model
  of `Where_outside_model`.

The repeat facts walk `inE().outV()` from every RichVertex without a bound, so no cycle may be
reachable backwards from a RichVertex.

### TinkerPop Compatibility Range

`IGremlinQueryEnvironment.ServerCompatibilityRange` is the range of TinkerPop versions by which
Gremlinq talks to the server, a `VersionRange` (`VersionRange.From(lowest, highest)`, with the released
versions in `TinkerPopVersions`; default 3.7.1 to 3.7.7).
`ConfigureServerCompatibilityRange(Func<VersionRange, VersionRange>)` changes it, on the
environment and, with the same name and shape, on a provider configurator, where it is given the
provider's default and wins over it. Neptune's `WithEngineVersion(Version)`, with the known
engines in `NeptuneEngineVersions`, sets the range AWS documents for an engine line (1.3.2 to
1.4.x: 3.7.1; 1.5.x: 3.8.0 to 3.8.1) through `ConfigureServerCompatibilityRange`, so the one
called last wins. The AspNet packages read `Gremlinq:ServerCompatibilityRange:Lowest` and
`:Highest` (on the Gremlinq level, an end left out stays at the provider's default): `UseProvider`
applies them for every provider as the first configurator transformation, after the provider's
default and before the `Configure` of its AspNet package. Neptune's
`Gremlinq:Neptune:EngineVersion` goes to `WithEngineVersion` in that `Configure` and so overrides
the range, just as calling both in that order in code does. `Lowest` decides what Gremlinq
sends, `Highest` decides how Gremlinq reads what comes back. Every consumer of the range (a step
or a GraphSON type whose form changed in TinkerPop 3.8) follows one of two rules:

- Every consumer that decides a form Gremlinq sends reads `Lowest`, through the internal helper
  `LowestIsAtLeast`: the form before 3.8 as long as `Lowest` is below 3.8.0, the 3.8 form once it
  is 3.8.0 or higher.
- Every consumer that decides how an answer is read reads `Highest`, through the internal helper
  `HighestIsAtLeast`. Today that is only Newtonsoft's `gx:Byte` table.

Both helpers compare versions as a whole, and a missing component counts as 0, so `3.8` equals
`3.8.0`. Gremlinq makes no assumption about which versions a server spans, and no test covers a
range whose bounds lie on different sides of a change, except the two contract facts
`Discard_adds_NoneStep_for_a_range_from_TinkerPop_3_7_7_to_3_8_2` and
`Object_from_typed_Byte_from_TinkerPop_3_7_to_3_8`.

A consumer decides when the query is built, by the step it adds, not in the serializer: a
query for a server from 3.8 on holds a `DiscardStep` where others hold a `NoneStep`
(`Traversal.Discard(environment)`), and the serializer translates each step to its own
instruction. A GraphSON type has no step to carry the choice, so the request writers and the
deserializers choose by the range of the environment they write or read for, the request
writers by `Lowest`, the deserializers by `Highest`: Providers.Core's
request converter takes `TinkerPop38GraphSon{2,3}Writer` instead of
`TinkerPop37GraphSon{2,3}Writer`, and Newtonsoft's type table reads a `gx:Byte` as an `sbyte`
instead of a `byte`. The 3.8 writers write an `sbyte` as `gx:Byte` and a `DateTimeOffset` as
`gx:OffsetDateTime`, through Gremlinq's own `TinkerPop38Serializers.OffsetDateTime` in the text of
TinkerPop's IO sample (`2007-12-03T10:15:30+01:00`); the 3.7 writers keep `g:Date`. The date
form follows the range like every other GraphSON type. How a server stores and compares the two
forms depends on the server. The 3.8 writers also write a strategy as `{"fqcn":…,"conf":{…}}` and
a strategy type as `g:Class`, as Gremlin.Net 3.8 writes them; the 3.7 writers keep a strategy's
configuration as its value and a type as an instance with `{}`. `LowestIsAtLeast` and
`HighestIsAtLeast` are not accessible outside Core and stay internal; each of those assemblies has
an internal `VersionRangeExtensions` with a copy of only the helper it uses, comparing the same
way: Providers.Core's `LowestIsAtLeast`, Support.NewtonsoftJson's `HighestIsAtLeast`.

A consumer's difference shows as an override in a `…38Base` class of
`test/Providers.GremlinServer.Tests`, written once and inherited by every class that answers like
its owner: `SerializationTests38Base` (3.8.2 only), `IntegrationTests38Base` (Gremlin Server 3.8.2, owner `IntegrationTests38`),
`IntegrationWithoutProjectionTests38Base` (without element projection, every override redirects to
`IntegrationTests38`), `TransactionIntegrationWithoutProjectionTests38Base` (the same on
`TinkerTransactionGraph`, where every request runs in a transaction, as on Neptune; the facts that
list a vertex's properties compare canonically, since they come in another order there, and owner
`TransactionIntegrationWithoutProjectionTests38` only for its two `Write_of_a_failed_query_*` facts:
a failed query is rolled back, its ids stay used up), `ObjectQueryIntegrationTests38Base` (every
override redirects to
`IntegrationTests38`) and `GroovyIntegrationTests38Base` (the customized server 3.8.2, owner
`GroovyIntegrationTests38` where the answer differs from `IntegrationTests38`). The in-memory
provider of Gremlinq.Extensions derives from `IntegrationWithoutProjectionTests38Base`.
`test/Providers.Neptune.Tests` has the same pair for Neptune engines: `SerializationTestsEngine15Base`
(engine 1.5, 3.8.0 to 3.8.1) overrides like `SerializationTests38Base`, `SerializationTestsEngine14`
(engine 1.4, 3.7.1) stays without overrides; both derive from Neptune's `SerializationTestsBase`.
Each override carries a comment naming the section of the
[3.8 upgrade notes](https://tinkerpop.apache.org/docs/3.8.0/upgrade/) it follows. A GraphSON
type's difference shows in the contract tests of `GraphsonSupportTestsBase` (facts ending in
`_from_TinkerPop_3_8`) and in `Graphson{2,3}BinaryMessageSerializationTests38Base` of `test/Core.Tests`,
for strategies and strategy types in `GraphSonBinarySupportTests` of `test/Providers.Core.Tests`,
and where the server answers differently for it, as for stored dates, in `IntegrationTests38Base`
and the bases that stack on it. The Groovy script for 3.8 is recorded by
`GroovyGremlinQuerySerializationTests38` of `test/Core.Tests`, a leaf of `GroovyGremlinQuerySerializationTestsBase` that
owns only the scripts 3.8 writes differently, plus the facts that exist only from 3.8 on.

## Coding Conventions

- Private fields use `_camelCase` prefix
- `var` is preferred everywhere
- Braces are optional for single-line blocks
- Fluent API chaining is the dominant style
- `ConfigureAwait(false)` is applied to awaited Tasks and ValueTasks in src; `CA2007` enforces it there and is off in test projects
- Solution and project names are added as preprocessor symbols (dots replaced with underscores)
- Every file is UTF-8 without BOM; a BOM is unwanted. `.editorconfig` sets `charset = utf-8` for every file, and `VerifyTestsModuleInitializer` calls `VerifierSettings.UseUtf8NoBom()`, since Verify writes snapshots with a BOM by default. Strip a BOM that an editor or a tool adds.

## Task-Specific Agent Guidance

### For Public API Changes
1. Modify the API in the appropriate src project
2. Run `test/PublicApi.Tests` in Release mode
3. Update corresponding `.verified.cs` files in `test/PublicApi.Tests`
4. Verify all target frameworks are covered (net8.0 through net10.0)
5. **Raise `version.json` in this same pull request** — to the next minor for an additive
   change, to the next major for a breaking one, keeping the `-preview.{height}` suffix
   (e.g. `14.1.2-preview.{height}` → `14.2.0-preview.{height}`). This is the only place
   the decision is ever made. Preparing a release just drops the preview suffix and moves
   on by one build number, so it can neither make nor recover a minor or major bump.

## Trust These Instructions

Use the information above directly. Only search the codebase if these instructions are incomplete or produce errors for your specific task.