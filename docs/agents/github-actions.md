# GitHub Actions workflows

[AGENTS.md › GitHub Actions workflows](../../AGENTS.md#github-actions-workflows) holds the rule:
third-party actions are SHA-pinned and every workflow passes `zizmor`. This
file is how.

- Pin third-party actions to a full 40-char commit SHA, never a movable tag
  (`uses: owner/action@<sha> # vX.Y.Z`). First-party internal reusable
  workflows may follow repo convention.
- Always pin to the latest release: resolve with
  `gh api repos/<owner>/<action>/releases/latest --jq .tag_name`, then
  `gh api repos/<owner>/<action>/commits/<tag> --jq .sha`. That resolves an
  annotated tag to its commit; `git/refs/tags/<tag>` would hand back the tag
  object's SHA instead.
- Every repo needs `.github/dependabot.yml` covering the `github-actions`
  ecosystem; add it if missing.
- `zizmor.yml` audits every workflow and composite action, and its findings
  arrive as code scanning alerts. Values from `needs`, `inputs` or
  `github.event` reach a `run:` through `env:`, never as `${{ }}` inside the
  script. A checkout sets `persist-credentials: false` unless the job pushes.
  A finding accepted on purpose gets an inline `# zizmor: ignore[<audit>]`
  with the reason in a comment beside it. Run it locally with `zizmor .`.
