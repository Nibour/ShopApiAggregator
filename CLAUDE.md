# CLAUDE.md

## C# Conventions

> Use when writing or modifying C# source code. Covers non-obvious defaults not caught by analyzers. Applies to `**/*.cs`.

Code style is enforced by `.editorconfig`, `.globalconfig`, and StyleCop analyzers — do not restate their rules.

### Non-Obvious Defaults

- XML doc comments required on all `public` and `protected` members in `src/` (suppressed in `tests/` and `samples/`).
- Avoid `null!` (null-forgiving operator) — fix the nullability flow instead of suppressing the warning.

### Comments

Applies to `src/`. Tests keep the guidance in the testing instructions.

- **No comments inside member bodies.** Anything worth saying goes in an XML doc comment on the member that says it.
- Document `private` and `internal` members — the analyzers only *require* docs on exposed elements, they do not object to more. Put the "why" in `<remarks>`.
- If the explanation is about one statement rather than the whole member, extract that statement into a named private method and document that instead.
- For logic inside lambdas or local functions where an XML doc comment is not applicable, extract the logic into a named private method and document that method instead.
- Never state what the code already shows, and never narrate history — a past bug, a change, or an answer to a reviewer belongs in the commit message, where it cannot go stale.
- Sole exception: the justification required beside a narrow analyzer suppression, which has nowhere else to live.

### Patterns

- Prefer **records** for DTOs, value objects, and other immutable data carriers.
- Use `LoggerMessage`-generated `partial` methods on a `partial class` — never log inline (e.g., `logger.LogInformation(…)`). Do not make existing types partial without explicit user sign-off. Do not fall back to inline logging.
- If a type cannot be made partial (no user sign-off obtained), do not modify its logging calls — surface the conflict to the user and wait for instruction rather than silently falling back to inline logging. Present at least these options: (1) make the type `partial`; (2) move the `LoggerMessage` methods to a separate type — group reusable messages in one shared class, and keep the rest in a per-type class.

## ASP.NET API Conventions

> Use when writing API endpoints, routing, middleware, request/response handling, OpenAPI configuration, or HTTP pipeline setup in ASP.NET. Covers Minimal API conventions, error handling, and endpoint organisation.

### Routing

- All endpoints live under `/api/v{apiVersion}/{resource}`.
- Default to `/api/v1` for projects without explicit API versioning.

### Endpoints

- Prefer **Minimal APIs**; use Controllers only when the endpoint group requires action filters, model binding customisation, or exceeds 10 endpoints sharing significant cross-cutting logic.
- Group related endpoints using `MapGroup()` with a shared prefix and tag.
- Use **typed results** (`TypedResults.Ok()`, `TypedResults.NotFound()`) over untyped `Results` for OpenAPI metadata inference.
- Return **`ProblemDetails`** (RFC 9457) for all error responses — configure via `AddProblemDetails()`.

### Authorisation

- Apply `.RequireAuthorization()` at the group level for protected resources.
- Reference policy names through `const string` fields on a shared static class (e.g., `.RequireAuthorization(AuthorizationPolicies.RequireAdminRole)`) instead of inline string literals.
- Mark public endpoints explicitly with `.AllowAnonymous()`.

### Request Handling

- Bind request data with **`[AsParameters]`** for complex parameter sets.
- Validate input at the endpoint boundary — use **filters** or **`IValidatableObject`** to fail fast.
- Use **`CancellationToken`** on all async endpoints.

### Endpoint Organisation

- One file per resource or feature area (e.g., `UserEndpoints.cs`, `OrderEndpoints.cs`).
- Register via extension methods on `IEndpointRouteBuilder`: `MapUserEndpoints()`.
- Keep endpoint lambdas thin — delegate business logic to injected services.

### OpenAPI

- Annotate endpoints with `.WithTags()` for grouping in the generated spec.

## Observability & Feature Flags

> Use when adding tracing, metrics, or feature flags: ActivitySource/Meter setup, IMeterFactory, semantic-convention instrument names and tags, OTLP exporter config, OpenFeature client usage and flag-key naming.

### OpenTelemetry

- One **`ActivitySource`** per logical component, named `Nibour.<Project>.<Component>`. Declare as `static readonly` on a dedicated `Telemetry` static class within the component (avoid scattering sources across every type).
- One **`Meter`** per component, named `Nibour.<Project>.<Component>` like its `ActivitySource`. Create it from the injected `IMeterFactory` in a metrics class registered as a singleton, and keep only its instruments as fields. The factory owns the meter's lifetime and isolates meters per DI container, so parallel tests do not observe each other's measurements. Use a `static` meter only in code without a DI container.
- Always wrap `StartActivity(...)` in a `using` — leaked activities skew downstream timings.
- **Activity names**:
  - When [OpenTelemetry semantic conventions](https://opentelemetry.io/docs/specs/semconv/) cover the operation (HTTP, DB, messaging, RPC), follow semconv exactly (`HTTP GET`, `db.query`, `messaging.process`).
  - For custom operations not covered by semconv: `<Verb><Object>` in PascalCase (`ProcessOrder`, `LoadConfiguration`). Avoid generic verbs like `Handle` or `Execute`.
- **Tags / attributes**: lowercase dotted, follow semantic conventions where they exist (`http.request.method`, `db.system`, `messaging.destination.name`). Project-specific tags use the `nibour.<area>.<name>` namespace.
- **Metric instruments**: follow semantic conventions where they cover the measurement (`http.server.request.duration`). Name custom instruments in lowercase dotted form under `nibour.<area>`, with snake_case words inside a segment, per the [semantic-convention naming rules](https://opentelemetry.io/docs/specs/semconv/general/naming/#metrics) (`nibour.checkout.orders`, `nibour.checkout.duration`). Keep units out of names and never append `_total`; Prometheus exporters add those suffixes themselves. Always set `unit` and `description` at creation, using UCUM units: `s` for durations recorded as `double`, a curly-brace annotation such as `{order}` for counts and `1` for ratios.
- **Resource attributes**: when a shared registration helper is added, it should populate `service.name` from `AssemblyName` and `service.version` from the GitVersion-computed `InformationalVersion`. Do not set them manually at call sites.
- **Exporter**: OTLP over gRPC, endpoint via `OTEL_EXPORTER_OTLP_ENDPOINT`. Do not register console exporters in `Release` builds.
- **Sampling**: parent-based with `TraceIdRatioBased` (1.0 in dev, configurable in prod). Do not set custom samplers without justification.

### OpenFeature

- Resolve flags through the configured OpenFeature client (obtained via DI, or `Api.Instance.GetClient()` if no DI integration is wired). Never call provider SDKs directly.
- **Flag keys**: `kebab-case`, prefixed by domain (`orders-allow-partial-fulfilment`, `auth-require-mfa`). Keys are stable contracts — treat renames like API breaking changes.
- Always pass `defaultValue:` — `client.GetBooleanValue("flag", defaultValue: false, context)`.
- **Evaluation context** is built once per request via the configured context provider — do not assemble ad-hoc contexts inline.
- Long-lived flags (kill switches, licensing) live in code; short-lived flags (rollouts, experiments) must have a removal date in their description and a tracking issue.

## Test Project Conventions

> Use when creating or modifying test projects under the tests/ folder. Covers naming conventions and structural guardrails. Applies to `tests/**`.

Build configuration is handled by `tests/Directory.Build.props` — do not restate its settings.

### Framework

- **Testing**: TUnit.
- **Mocking**: NSubstitute (analyzers auto-added when referenced).

### Naming

- Test project: `<ProjectUnderTest>.Tests` (matches InternalsVisibleTo default).
- Test classes: `<ClassUnderTest>Tests`.
- Test methods: must use `MethodName_Condition_ExpectedResult` format. Example: `Add_NegativeNumbers_ThrowsArgumentException`.

### Structure

- Follow **Arrange / Act / Assert**.
- Always propose a set of basic tests for new or changed code. A basic test set must include at minimum: one happy-path test, one test per documented edge case or boundary condition, and one test for each expected exception.
- If no edge cases are explicitly documented, use judgment to identify and cover the most likely boundary conditions (e.g. null inputs, empty collections, zero/max values) and note the assumption in a comment.
