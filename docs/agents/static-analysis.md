# Static analysis

[AGENTS.md › Static analysis](../../AGENTS.md#static-analysis) holds the rules,
one line each. This file is the detail: why each one exists, and what to write
instead.

Two tools police this code and they overlap: the build runs the .NET analyzers
at `AnalysisMode=All` plus StyleCop with `TreatWarningsAsErrors`, and CodeQL
runs the `security-and-quality` suite on every pull request. The build sees
`[SuppressMessage]` attributes and `.editorconfig` severities; CodeQL does not.
A decision recorded only in code therefore comes back as a CodeQL alert unless
it is recorded in `.github/codeql/codeql-config.yml` too.

Write code that trips neither:

- **Join paths with `Path.Join`, never `Path.Combine`.** `Path.Combine` returns
  its later argument alone once that argument turns out to be rooted, silently
  discarding the directory you meant to stay inside; `Path.Join` always
  concatenates. This is defence in depth, not a substitute for sanitising: a
  name that crosses the trust boundary — a content provider's `DISPLAY_NAME`,
  anything read back out of an imported file — still goes through a sanitiser
  first (Lagebuch's `SafeFileName.Sanitize` is the one to copy).
- **Give every `catch (Exception)` a per-member `[SuppressMessage("Design",
  "CA1031", Justification = "...")]`** that says where the failure surfaces —
  a bound error string, a documented `null` contract, an event. The build
  rejects the catch without one; the justification is also what makes CodeQL's
  duplicate finding defensible instead of an open alert nobody can explain.
- **Never dispose a local by hand — put it in `using`, even when it only
  exists on some paths** (`cs/missed-using-statement`). CA2000 is satisfied by
  a `finally { x?.Dispose(); }`, so the build never objects; CodeQL does, and
  this shape has been flagged on review again and again:

  ```csharp
  FileStream? handle = null;
  try { if (OperatingSystem.IsWindows()) handle = new FileStream(…); … }
  finally { handle?.Dispose(); }
  ```

  `using` accepts `null`, so a conditional resource is still one line:
  `using var handle = OperatingSystem.IsWindows() ? new FileStream(…) : null;`.
  When the resource has to be released *before* other cleanup in a `finally`
  runs — unlock a file, then delete its directory — a `using var` declaration
  is wrong, because it disposes at the end of the method, after the `finally`.
  Use a `using (…) { … }` block inside the `try`, so its scope ends first.
  If the block never reads the object — it only has to exist, as a file lock
  does — give `using` the bare expression, `using (cond ? new X(…) : null)`;
  naming a variable nobody reads trips `cs/useless-assignment-to-local`.
  The one exception is a method that has to hand a disposable to its caller:
  CA2000 and this query pull in opposite directions there, so return plain
  data and build the object where it is used (see `HostIdentity`, #503).
- **Leave no dead locals.** `IDE0059` is a warning here and warnings are
  errors. Use `_` for a value you do not need, including inside a tuple
  deconstruction or an `out var` call.
- **Never compare `double` or `float` with `==` or `!=`** (`cs/equality-on-floats`).
  This bites hardest in UI tests, where it is tempting to find a control by a
  layout value — `OfType<StackPanel>().First(p => p.MaxWidth == 720)`. Find
  controls by `x:Name` instead, adding the name to the `.axaml` if it has none;
  that is what `OpenErrorBanner` and `RecentFilesHint` are for. Where a number
  really is the subject, assert on it with a tolerance — xUnit's
  `Assert.Equal(expected, actual, precision: 0)`, or `Math.Abs(a - b) <= 1.0` —
  and never with `Assert.Equal(0, someDouble)`, which is an exact comparison
  wearing a method call.
- **Never type-test a value against a type it already is** (`cs/useless-type-test`).
  Neither the compiler nor the analyzers warn, so `make clean ci` passes and
  the pull request's code scanning blocks it instead. Avalonia makes this easy
  to miss, because the hierarchy is deep: every `Visual` is a `StyledElement`
  and therefore an `ILogical`, so `visual is ILogical logical` is always true
  (#555). Pass the value directly — `root.IsLogicalAncestorOf(visual)`. The
  quick proof is to delete the test and build: if it still compiles, the test
  was useless.
- **Never call an API the toolchain marks obsolete.** When the warning names
  the replacement, use it — `TextBox.Watermark` → `PlaceholderText`. On the C#
  side `TreatWarningsAsErrors` already fails the build (CS0612/0618/0619), but
  Avalonia's XAML compiler logs through MSBuild and slipped past it, so
  `Directory.Build.props` escalates `AVLN5001` separately. Note that a XAML
  deprecation only surfaces on a **full** rebuild — an incremental build skips
  the XAML compile, which is how a deprecated `Watermark` once shipped
  unnoticed. If a deprecation ever genuinely has to stand, suppress that one
  occurrence with a written justification; never widen `NoWarn`.
  A `PART_` name in a control template is not an obsolete member, so nothing
  warns when the theme renames one: Avalonia 12's Fluent `TextBox` has
  `PART_Placeholder` and `PART_FloatingPlaceholder`, and a selector still on
  `PART_Watermark` compiles and matches nothing (#129). `ThemeContrastTests`
  holds the placeholder's colour.

Nine more CodeQL queries kept coming back on code that had passed
`make clean ci`: useless casts, loss of precision, constant conditions,
reference equality on `object`, missing `readonly`, empty catch blocks,
catching `NullReferenceException` and over-complex blocks. **Before pushing
`.cs` code, read the table in
[codeql-alerts.md](codeql-alerts.md)**: it shows the
shape that trips each one and what to write instead.

**Run `make codeql` before pushing a branch that touches `.cs` code.** It runs
the pull request's CodeQL analysis on this machine: the same CodeQL bundle (read
from the action commit `codeql.yml` pins), the same `security-and-quality`
queries, the same build and the same exclusions. It fails when a result lands
on a line the branch changed, which is what the ruleset would block. A first
run takes about ten minutes; the bundle is cached under `~/.cache/fwassist-codeql`.
`scripts/codeql-results.py` is shared with CI. It drops every result in generated
code under `obj/` before upload, because `paths-ignore` cannot. Generated code
therefore never opens an alert and never needs an exclusion.

A new CodeQL alert is never left open and never dismissed without a written
reason, and a `code_scanning` ruleset rule blocks a pull request that
introduces one. Fix it in code by default. **Before excluding a query or
dismissing an alert, read
[codeql-alerts.md](codeql-alerts.md)**: it says when
each is allowed, and why `paths` cannot scope the CodeQL config here.
