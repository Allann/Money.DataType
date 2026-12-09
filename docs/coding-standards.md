# Coding Standards

These standards apply to all C# code in this repository. Where a rule here conflicts with a tool default, this document wins; where this document is silent, follow Microsoft's official C# guidance (see §3).

**Enforcement:** style and lint rules live in `.editorconfig` and are enforced at build time. A rule that only exists in this document is a guideline; a rule that exists in `.editorconfig` is the law. If you find yourself writing a rule here that could be expressed in `.editorconfig`, put it there instead.

---

## 1. Prefer functional over object-oriented

Model the problem as **data flowing through functions**, not as objects with behaviour and state.

### Do
- Write **pure functions**: output depends only on input; no side effects; no hidden state. Pure logic goes in `static` methods on `static` classes.
- Keep **side effects at the edges** (HTTP endpoints, I/O, logging, clock, configuration). The core domain should be callable with no DI container, no mocks and no setup.
- Use **expressions over statements**: switch expressions, pattern matching, ternaries, expression-bodied members, LINQ.
- **Compose** small functions rather than building class hierarchies.
- Represent outcomes as **values**. Return a result type (e.g. `Result<T>` or a discriminated union of records) for expected failures such as validation errors. Use exceptions only for truly exceptional, unrecoverable conditions.
- Pass dependencies as **parameters** (including `Func<>` delegates) before reaching for interfaces and constructor injection.

### Avoid
- Inheritance for code reuse. Use composition and functions. (`abstract` base classes need a written justification in the PR.)
- Classes that exist only to hold one method. Make it a static function.
- "Manager", "Helper", "Processor" or "Service" classes that mix state and behaviour.
- Mutable fields and properties used to pass data between methods.
- Interfaces with a single implementation, unless they mark a side-effect boundary (I/O, time, external systems) that tests need to substitute.

### When OO is acceptable
- **Framework integration points**: ASP.NET Core hosting, DI registration, middleware and options classes. Follow the framework's expected shape.
- **Side-effect boundaries** that need substitution in tests (e.g. `TimeProvider`, HTTP clients).
- **Requirement-mandated signatures**, e.g. the `out string` parameter required by the brief. Keep these at the boundary as a thin adapter over a pure core function, and comment why the shape exists.

```csharp
// ✅ Pure core: total function, value-based result
public static class NumberToWords
{
    public static Result<string> Convert(decimal amount) => amount switch
    {
        < 0 => Result.Fail<string>("Negative amounts are not supported."),
        > MaxValue => Result.Fail<string>($"Amount must not exceed {MaxValue:N2}."),
        _ => Result.Ok(Compose(amount)),
    };
}

// ✅ Boundary adapter: the out-parameter shape the brief requires
public static bool TryConvert(string? input, out string words, out string error)
{
    var result = Parse(input).Bind(NumberToWords.Convert);
    (words, error) = result.IsSuccess ? (result.Value, "") : ("", result.Error);
    return result.IsSuccess;
}
```

---

## 2. Prefer immutable

Data should not change after it's created. To "change" something, create a new value.

### Do
- Use **`record`** (or `readonly record struct` for small value types) for data and DTOs.
- Use **`init`** accessors or primary-constructor parameters. Don't use `set`.
- Use **`with` expressions** to derive modified copies.
- Mark fields **`readonly`** and structs **`readonly struct`**.
- Expose collections as **`IReadOnlyList<T>`**, **`IReadOnlyDictionary<TKey,TValue>`**, or `ImmutableArray<T>` / `FrozenDictionary<TKey,TValue>` for lookup tables.
- Declare lookup tables (e.g. number words) as `static readonly` and build them once.
- Prefer `const` for compile-time constants.
- Use **local variables assigned once**. Reassigning a local is a smell; extract a function instead.

### Avoid
- Public setters, mutable static state, and `List<T>`/arrays on public surfaces.
- Mutating method arguments.
- `ref`/`out` parameters, except at requirement-mandated boundaries (see §1) or `Try*` patterns at the edge.
- Loop accumulators where a LINQ projection or aggregate is clearer. (Performance-critical code may use a local `StringBuilder` or `Span<T>`, provided the mutation never escapes the method.)

```csharp
// ✅ Immutable request/response contracts
public sealed record ConvertRequest(string Input);
public sealed record ConvertResponse(string Words);

// ✅ Immutable lookup table
private static readonly ImmutableArray<string> Units =
[
    "ZERO", "ONE", "TWO", "THREE", "FOUR", "FIVE", "SIX", "SEVEN", "EIGHT", "NINE",
    "TEN", "ELEVEN", "TWELVE", "THIRTEEN", "FOURTEEN", "FIFTEEN", "SIXTEEN",
    "SEVENTEEN", "EIGHTEEN", "NINETEEN",
];
```

---

## 3. Follow Microsoft's C# 14 guidance by default

Target **C# 14 / .NET 10**. Where this document doesn't say otherwise, follow these Microsoft references:

- [.NET C# coding conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- [C# identifier naming rules and conventions](https://learn.microsoft.com/dotnet/csharp/fundamentals/coding-style/identifier-names)
- [Framework design guidelines](https://learn.microsoft.com/dotnet/standard/design-guidelines/)
- [What's new in C# 14](https://learn.microsoft.com/dotnet/csharp/whats-new/csharp-14)

### Project settings (every `.csproj`, or once in `Directory.Build.props`)
```xml
<PropertyGroup>
  <TargetFramework>net10.0</TargetFramework>
  <LangVersion>14.0</LangVersion>
  <Nullable>enable</Nullable>
  <ImplicitUsings>enable</ImplicitUsings>
  <TreatWarningsAsErrors>true</TreatWarningsAsErrors>
  <AnalysisLevel>latest-recommended</AnalysisLevel>
  <EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
</PropertyGroup>
```

### Key conventions (summary; Microsoft's docs are authoritative)
- **Naming:** `PascalCase` for types, members, constants and namespaces; `camelCase` for locals and parameters; `_camelCase` for private fields; `I` prefix for interfaces; `Async` suffix for async methods.
- **Files:** one top-level type per file; file name matches the type; **file-scoped namespaces**.
- **Nullability:** nullable reference types on, with no `!` (null-forgiving) without a comment explaining why. Validate at the boundary and keep the core non-null.
- **`var`:** use it when the type is obvious from the right-hand side; otherwise state the type.
- **Collections:** use collection expressions (`[]`, `[..a, ..b]`).
- **Strings:** use interpolation. Use `CultureInfo.InvariantCulture` for any parsing or formatting that isn't user-facing display.
- **Numbers:** use `decimal` for money. Never use `float`/`double` for currency.
- **Async:** async all the way down; no `.Result`/`.Wait()`; pass `CancellationToken` through public async APIs.
- **Visibility:** classes are `sealed` and `internal` unless they need to be otherwise.
- **XML docs:** required on every public member.

### C# 14 features: when to use them
| Feature | Guidance |
|---|---|
| Extension members (`extension` blocks) | ✅ Preferred for functional-style helpers on existing types, including extension properties. They fit the "functions over objects" rule. |
| `field` keyword | ✅ Use for `init` validation without a hand-written backing field. |
| Null-conditional assignment (`a?.B = c`) | ⚠️ Rarely needed in immutable code; acceptable at boundaries. |
| Implicit `Span<T>` / `ReadOnlySpan<T>` conversions | ✅ Use in hot paths for parsing. Keep spans internal to a method. |
| `nameof` with unbound generics (`nameof(List<>)`) | ✅ Use for logging and diagnostics. |
| Modifiers on simple lambda parameters | Use only when needed. |
| User-defined compound assignment operators | ❌ Avoid. These mutate in place, which conflicts with §2. |

---

## 4. Use `.editorconfig` for lint and style

- A single **`.editorconfig` at the repo root** is the source of truth for formatting, naming and code-style rules.
- **Severity matters:** rules that encode this document are set to `warning`, which `TreatWarningsAsErrors` turns into a build error. Use `suggestion` only for genuinely subjective preferences.
- **Formatting:** run `dotnet format` before committing. CI runs `dotnet format --verify-no-changes` and fails on drift.
- **No suppressions without a reason:** `#pragma warning disable` and `[SuppressMessage]` need a `Justification` or comment, and should be scoped as narrowly as possible. Never suppress in `.editorconfig` just to make the build pass.
- **No other style tools:** no StyleCop or ReSharper-only settings. Keep the toolchain to the .NET SDK's built-in analyzers, which matches the brief's no-third-party-packages restriction.
- **Changing a rule** means a PR that updates `.editorconfig` *and* this document, if it's a rule this document mentions.

See the accompanying `.editorconfig` for the concrete rule set.

---

## 5. Quick review checklist

- [ ] Is the core logic pure and testable without mocks?
- [ ] Are side effects confined to the edges?
- [ ] Is all data immutable (`record`, `init`, `readonly`, read-only collections)?
- [ ] Are expected failures values, not exceptions?
- [ ] Does it build with zero warnings, and does `dotnet format --verify-no-changes` pass?
- [ ] Is every deviation from this document commented with the reason?
