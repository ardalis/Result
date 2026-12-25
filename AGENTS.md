# AGENTS.md

Guidance for AI coding agents (and human contributors) working in this repository.

## What This Is

`Ardalis.Result` implements the Result pattern: a way for service/domain methods to return success *or* one of many non-success states (NotFound, Invalid, Conflict, Forbidden, etc.) without throwing exceptions, in a form that maps cleanly onto HTTP status codes. The repo ships five NuGet packages, all released together under one version:

- **`Ardalis.Result`** (`src/Ardalis.Result`) — the core abstraction. No third-party dependencies. The other packages and any consumer depend on this.
- **`Ardalis.Result.AspNetCore`** (`src/Ardalis.Result.AspNetCore`) — translates `Result`/`Result<T>` into MVC `ActionResult` and Minimal API `IResult`. Depends on the ASP.NET Core shared framework.
- **`Ardalis.Result.FluentValidation`** (`src/Ardalis.Result.FluentValidation`) — a single extension (`ValidationResult.AsErrors()`) bridging FluentValidation failures into `ValidationError`s.
- **`Ardalis.Result.FluentAssertions`** (`src/Ardalis.Result.FluentAssertions`) — `ShouldBe*` test assertions for results.
- **`Ardalis.Result.Shouldly`** (`src/Ardalis.Result.Shouldly`) — the same `ShouldBe*` assertions built on Shouldly. They extend `Result<T>`, so they also work on non-generic `Result` (which is a `Result<Result>`).

All five packages share one version, taken from the GitHub release tag at publish time (see CI and Publishing). Project files carry **no** `<Version>`; `src/Directory.Build.props` defaults it to `0.0.0-local` so local and CI builds are never mistaken for a release. Release notes live in the GitHub release; each package's `PackageReleaseNotes` links to it.

## Common Commands

Run from the repo root. The solution file is `Ardalis.Result.slnx` (the XML solution format; it replaced `Ardalis.Result.sln`, so it needs the .NET 9.0.200 SDK or later, or Visual Studio 17.13+). It's the only solution in the root, so `dotnet` commands find it without naming it; CI names it explicitly.

```bash
dotnet restore
dotnet build --configuration Release --no-restore
dotnet test                                   # all test projects, all target frameworks
```

> **Runtime gotcha:** the projects target `net10.0`/`net11.0` (and `net48`; the libraries also target `netstandard2.0`). Tests do **not** auto-roll-forward to a newer runtime — if the .NET 10 or .NET 11 runtime isn't installed, `dotnet test` aborts with *"You must install or update .NET to run this application."* Either install those runtimes (CI does this) or set `DOTNET_ROLL_FORWARD=LatestMajor` to run the existing targets on whatever newer runtime you have:
>
> ```bash
> DOTNET_ROLL_FORWARD=LatestMajor dotnet test --framework net10.0
> ```
>
> Rolling forward is good enough for the unit tests, but the `*.FunctionalTests` sample projects can fail spuriously that way (ASP.NET Core apps hosted on a newer runtime). Use the real runtimes when those matter.

Run one test project:

```bash
dotnet test tests/Ardalis.Result.UnitTests/Ardalis.Result.UnitTests.csproj
```

Run a single test or class with a filter (xUnit; filter on the fully-qualified name or method):

```bash
dotnet test tests/Ardalis.Result.UnitTests/Ardalis.Result.UnitTests.csproj --filter "FullyQualifiedName~ResultBind"
```

Pin to one framework when a project multi-targets (avoids running the same test under net10.0/net11.0/net48):

```bash
dotnet test tests/Ardalis.Result.UnitTests/Ardalis.Result.UnitTests.csproj --framework net11.0
```

Run the sample apps:

```bash
dotnet run --project sample/Ardalis.Result.SampleWeb            # MVC + ApiEndpoints + MediatR sample, has Swagger
dotnet run --project sample/Ardalis.Result.SampleMinimalApi     # Minimal API sample (net11.0 only)
```

## Multi-targeting and Toolchain (read before touching `.csproj`/`Directory.Build.props`)

Target frameworks are **not** set in individual project files. They come from per-area `Directory.Build.props`, each of which defines `NetCoreFrameworks` (currently `net10.0;net11.0`) and a `TargetFrameworks` built from it:

- `src/Directory.Build.props` → `netstandard2.0;net10.0;net11.0`, plus packaging metadata (`GeneratePackageOnBuild`, authors, SourceLink, etc.).
- `tests/Directory.Build.props` → `net48;net10.0;net11.0`.
- `sample/Directory.Build.props` → `net48;net10.0;net11.0`, `Nullable` enabled.

To change the supported .NET versions across the whole repo, edit `NetCoreFrameworks` in these three files — not the individual projects. Projects that must pin a framework override `TargetFrameworks` locally (e.g. the Minimal API sample and its tests are `net11.0` only; `Ardalis.Result.AspNetCore` uses `$(NetCoreFrameworks)` so it never targets `net48`/`netstandard2.0`).

Other cross-cutting build facts:

- **Central Package Management** is on (`Directory.Packages.props`, `ManagePackageVersionsCentrally=true`). Add/upgrade dependency versions there with `<PackageVersion>`; reference them in `.csproj` with a bare `<PackageReference Include="..." />` (no `Version`). Use `VersionOverride` only for per-framework pins (e.g. `Microsoft.AspNetCore.Mvc.Testing` is pinned to 10.x for net10.0, and `FluentValidation` stays on 11.x for targets older than net8.0, since 12.x is net8.0+ only). `FluentAssertions` is deliberately held on 7.x: 8.0+ is under a commercial license, and `Ardalis.Result.FluentAssertions` would pass that on to its consumers.
- **PolySharp** is a global package reference, so modern C# syntax (`init` accessors, `record`, collection expressions like `[]`, `required`) compiles even on `netstandard2.0` and `net48`. Don't add manual polyfills for these.
- **SourceLink** (`Microsoft.SourceLink.GitHub`) is added as a package only for packable projects below `net8.0` (the .NET 8+ SDK includes it).
- **net48 caveat:** `net48` is kept in tests/samples purely to verify the core library stays usable from .NET Framework. `net48` tests run **only on Windows**: the .NET 11 SDK dropped Mono support, so on Linux/macOS `dotnet test` aborts those targets with *"Running .NET Framework tests is supported on Windows only."* On non-Windows machines, pin `--framework net11.0` (or net10.0). net48 support is sensitive; verify net48 still builds when changing targets.

## CI and Publishing

- **`.github/workflows/dotnetcore.yml`** is the PR/main build, in two jobs. **`build`** (ubuntu) installs .NET 10 + 11, then `restore` → `build -c Release` (this still compiles the net48 targets) → `dotnet test --framework net10.0` and `--framework net11.0` with `XPlat Code Coverage`. **`net48`** (windows-latest) runs the four net48-targeting test projects with `--framework net48` — if you touch multi-targeting, expect this job to catch regressions. Coverage (from the Linux job only) is summarized and posted back to the PR by `comment-on-pr.yml`.
- **`publish.yml`** publishes **every** package under `src/` to NuGet when a GitHub **release is published**, all at the release's version: tag `v10.2.0` → `10.2.0`, `v11.0.0-beta.1` → `11.0.0-beta.1` (passed as `-p:Version` and `-p:ReleaseTag` to build and pack). The tag must look like `vX.Y.Z` or `vX.Y.Z-suffix`, and a suffix requires the release to be marked pre-release (and vice versa), or the workflow fails before building. It then runs the net10.0/net11.0 tests, packs each `src/*/*.csproj`, and pushes with `--skip-duplicate` (so re-running a partly pushed release is safe). To release: merge to `main`, then publish a GitHub release with the new tag and its notes. Don't add a `<Version>` to a project file. It authenticates with **NuGet trusted publishing** (OIDC via `NuGet/login`), not a stored API key. The trusted publishing policy on nuget.org is tied to this repo and the `publish.yml` file name, so renaming the workflow breaks publishing until the policy is updated.
- **`jekyll-gh-pages.yml`** publishes `docs/` to <https://result.ardalis.com> on changes under `docs/`.

## Architecture

### Core result types (`src/Ardalis.Result`)

- **`ResultStatus`** (enum) is the spine of the whole library: `Ok, Created, Error, Forbidden, Unauthorized, Invalid, NotFound, NoContent, Conflict, CriticalError, Unavailable, Accepted`. Almost every behavior is a `switch` over this enum, so **adding a new status means updating every such switch** — the translation maps in `ResultStatusMap`/`MinimalApiResultExtensions` and the `HandleNonSuccessStatus` helpers in `ResultExtensions` will all need a new arm (some throw `NotSupportedException` on unknown statuses).
- **`Result<T>`** is the central type. Instances are created through static factory methods (`Result<T>.Success(value)`, `.NotFound()`, `.Invalid(...)`, `.Created(...)`, `.Conflict(...)`, etc.), **not** the constructors. `IsSuccess` is true for `Ok`, `Created`, `NoContent`, and `Accepted`. Carries `Value`, `Errors` (strings), `ValidationErrors`, `SuccessMessage`, `CorrelationId`, and `Location` (for `Created` and `Accepted`).
- **`Result`** (non-generic, `Result.Void.cs`) inherits from `Result<Result>` — a deliberate quirk so the void result flows through the same generic machinery. It **re-declares** the factory methods with `new` (e.g. `Result.NotFound()` returns `Result`, while `Result<T>.NotFound()` returns `Result<T>`). When adding a factory/status, add it in `Result.cs`, `Result.Void.cs` *and* `PagedResult.cs`, and add any non-success factory to `IResultFactory<TSelf>` too.
- **`IResultFactory<TSelf>`** (`IResultFactory.cs`, `#if NET7_0_OR_GREATER`) exposes the non-success factories as `static abstract` members. `Result<T>` implements `IResultFactory<Result<T>>`, `Result` implements `IResultFactory<Result>`, and `PagedResult<T>` implements `IResultFactory<PagedResult<T>>` (it re-declares the failure factories with `new`, on every target framework, and leaves `PagedInfo` null). So generic code such as a MediatR pipeline behavior can write `where TResponse : IResultFactory<TResponse>` and `TResponse.Invalid(errors)`. It doesn't exist on `netstandard2.0`/`net48`, so guard any code or tests that use it.
- **`IResult`** is the non-generic, value-type-erased contract (`Status`, `Errors`, `ValidationErrors`, `ValueType`, `GetValue()`, `Location`). The ASP.NET Core layer translates against `IResult` so it works uniformly for `Result` and `Result<T>`.
- **Implicit conversions** make the happy path terse: `T → Result<T>` (auto-success), `Result<T> → T` (unwrap `Value`), and `Result → Result<T>` (carry a non-success `Result` into a typed context). Be aware these exist when reasoning about overload resolution.
- **`Map`/`Bind` (`ResultExtensions.cs`)** implement Railway-Oriented Programming. `Map(func)` transforms `Value` on success and passes non-success states through unchanged; `Bind(func)` chains another `Result`-returning call and short-circuits on failure. Both have full sync + `Task`-based async overloads (`MapAsync`/`BindAsync`) covering `Result`/`Result<T>` in every position. All non-success propagation funnels through the private `HandleNonSuccessStatus` helpers, which rebuild the equivalent failed result of the destination type — keep these in sync with each other and with `ResultStatus`.
- **Supporting types:** `ValidationError` (`Identifier`, `ErrorMessage`, `ErrorCode`, `Severity`) + `ValidationSeverity` (`Error`/`Warning`/`Info`); `ErrorList` (record bundling error messages + optional `CorrelationId`); `PagedResult<T> : Result<T>` adds `PagedInfo` (use `result.ToPagedResult(pagedInfo)`); `IResultExtensions` adds `IsOk()`/`IsNotFound()`/etc. predicates over `IResult`.

### ASP.NET Core translation (`src/Ardalis.Result.AspNetCore`)

Two independent translation paths, both keyed off `ResultStatus`:

1. **MVC → `ActionResult`.** Either apply `[TranslateResultToActionResult]` (an `ActionFilterAttribute` that rewrites the action's `ObjectResult` in `OnActionExecuted`) or call `result.ToActionResult(this)` / `this.ToActionResult(result)` inside an action. Both funnel into the internal `ToActionResult(this ControllerBase, IResult)` in `ActionResultExtensions.cs`.
2. **Minimal API → `Microsoft.AspNetCore.Http.IResult`.** Call `result.ToMinimalApiResult()`. Implemented in `MinimalApiResultExtensions.cs`, guarded by `#if NET6_0_OR_GREATER`, mapping each status to `Results.Ok/NotFound/Conflict/Problem/...` with `ProblemDetails` payloads.

The status→HTTP mapping for the MVC path is configurable through **`ResultStatusMap`** / `ResultStatusOptions`. `AddDefaultMap()` defines the baseline (e.g. `Error → 422`, `Invalid → 400 ValidationProblemDetails`, `NotFound → 404 ProblemDetails`). Consumers customize it via `MvcOptionsExtensions`: `services.AddControllers(o => o.AddDefaultResultConvention())` or `o.AddResultConvention(map => map.For(...).Remove(...))`. The same map also drives **API metadata**: `ResultConvention` emits `[ProducesResponseType]` for each mapped status (except `Created` and `Accepted`) on every `[TranslateResultToActionResult]` endpoint (so Swagger/NSwag see them), and `[ExpectedFailures(...)]` narrows which statuses a given endpoint advertises. A status listed in `ExpectedFailures` must exist in the configured `ResultStatusMap`.

### Samples (`sample/`)

`Ardalis.Result.Sample.Core` holds framework-agnostic domain services/validators reused by the web samples and their tests. `SampleWeb` demonstrates the MVC/ApiEndpoints/MediatR usage (including a `BadApproaches/` folder showing the anti-patterns the library replaces); `SampleMinimalApi` demonstrates `ToMinimalApiResult`. The `*.FunctionalTests` projects spin these up via `Microsoft.AspNetCore.Mvc.Testing`.

## Testing Conventions

- **xUnit** throughout, with **FluentAssertions** for assertions, **Moq** where mocking is needed, and **coverlet** for coverage.
- Test files/classes are named `<TypeUnderTest><Member>` — one file per method/behavior under test (e.g. `ResultConstructor.cs`, `ResultBind.cs`, `ResultMapAsync.cs`, `PersonServiceCreate.cs`). Follow this pattern when adding tests rather than one large file per class.
- `Ardalis.Result.FluentAssertions.UnitTests` and `Ardalis.Result.Shouldly.UnitTests` test the assertion helpers themselves; their `FailureResults/` and `SuccessFullResults/` folders mirror each `ResultStatus`. The Shouldly tests also cover typed `Result<T>` results (`GenericResults/`) and check that each kind of assertion throws on a mismatch (`AssertionFailures/`).
- Public API and behavior changes that span frameworks should be validated against `net48` as well (see the CI net48 step), since that target is the reason several compatibility constraints exist.
