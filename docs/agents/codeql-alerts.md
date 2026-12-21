# CodeQL alerts

[AGENTS.md › Static analysis](../../AGENTS.md#static-analysis) holds the rule:
write code that trips neither the build nor CodeQL, run `make codeql` before
pushing `.cs` code, and never leave an alert open. This file lists the queries
that keep coming back and what to do when one fires.

## Queries that keep coming back

These queries came back on Lagebuch pull request after pull request in
September and October 2026: 69 review comments across 22 PRs, every one of
which had passed `make clean ci`. Where a Roslyn rule covers part of a query, `.editorconfig`
now raises it into the build, so that part fails locally. The rest is shape to
avoid:

| Query | Shape that trips it | Write instead | Build catches |
|---|---|---|---|
| `cs/useless-upcast`, `cs/useless-cast-to-self` | `(IFoo)foo`, or `(Guid?)null` inside a tuple, to steer type inference | Give the type its own place: `IFoo key = foo;`, `Assert.Equal<(Kind, Guid?)>((Kind.A, null), …)`, `Select<TIn, TOut>(…)` | `IDE0004`, the plain casts only |
| `cs/loss-of-precision` | `14 * depth` or `tile * 256` handed to a `float`/`double`/`long` | Widen an operand first: `14f * depth`, `tile * 256.0`, `(long)a * b` | — |
| `cs/constant-condition` | A `switch` arm or `?.` that the preceding code already decided, e.g. `null =>` after a non-null pattern | Drop the arm or the `?`; cover the remaining cases with `_ =>` | `CA1508`, in part |
| `cs/reference-equality-with-object` | `b.DataContext == row`: both sides typed `object` | `ReferenceEquals(b.DataContext, row)` | — |
| `cs/missed-readonly-modifier` | A field assigned only in the constructor | `readonly` | `IDE0044` |
| `cs/empty-catch-block` | `catch (X) { }` | A comment inside the block saying why the failure may vanish, or the failure surfacing as [in AGENTS.md](../../AGENTS.md#c-and-net) | — |
| `cs/catch-nullreferenceexception` | `catch (NullReferenceException)` | Check for `null` before the call | — |
| `cs/complex-block` | Four loops or `if`s with bodies one after another in one block | Pull the repeated loop into a helper | — |

## When an alert appears

When a new CodeQL alert appears, never leave it open and never dismiss it
without a written reason:

1. **Fix it in code** if it is real. This is the default.
2. **If the query duplicates a rule the build already governs** — a CA or SA
   rule the repository has deliberately configured — exclude it by id in
   `.github/codeql/codeql-config.yml`, with a comment naming that rule and why
   the build's handling is the finer-grained one. Never exclude a query
   carrying a security severity.
3. **Only for a site-specific false positive**, dismiss that single alert with
   a comment explaining it. Prefer 1 and 2: a dismissal lives outside the
   repository, so no reviewer and no future reader ever sees the reasoning.

A `code_scanning` ruleset rule blocks a pull request that introduces a new
alert, so this is enforced rather than advisory.

Note that `paths` and `paths-ignore` do **not** work in the CodeQL config here:
GitHub restricts them to interpreted languages or `build-mode: none`, and this
is C# under `build-mode: manual`. Scope by rule id, or by the build target in
`codeql.yml`.
