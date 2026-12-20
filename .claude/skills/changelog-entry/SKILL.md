---
name: changelog-entry
description: Use when a pull request touches src/ and needs its changelog.d fragment, or when writing or fixing a changelog entry - file name, type, wording and what never goes in it.
---

# Changelog entries

Moved from `AGENTS.md`, which keeps the one-line rule.

Any PR touching `src/` must add **exactly one** changelog entry, as its own
file in `changelog.d/`, named `+<slug>.<type>.md`, where `<type>` is one of
`added`, `changed`, `deprecated`, `removed`, `fixed` or `security`. The file
holds the entry text as plain prose, with no leading `- `; reference issues
inline (`(#302)`). CI enforces that an entry exists — the `changelog entry` job
runs `towncrier check` — so do it in the same PR, not as a follow-up.

The entry is **English** and **one sentence**. `CHANGELOG.md` is one language
throughout, the way the README's user half is German for Feuerwehr crews and
`SECURITY.md` is English for security researchers; German terms of art stay
German — Stoppuhr, Atemschutz, Übung — because that is what the app says on
screen. The same job warns when an entry looks German, but only warns: it
cannot tell a Fachbegriff from a German sentence.

**Never write a pull request link into the fragment.** The rendered bullet
carries one — `- [#334](…/pull/334) - The PDF's Aufgaben section marks …` — but
it is recovered from git by `scripts/changelog-prlinks.py` when the release is
cut, because the number does not exist while the PR is open. An *issue*
reference inline is a different thing and stays in the prose.

One entry, not one per commit. A pull request is one change as far as the
release notes are concerned, and the entry describes what it does for the
reader, never the layers it was built in: a feature split across domain,
persistence and UI commits is still a single entry. A PR that also carries an
unrelated fix folds that into the same entry rather than adding a second file —
if the two really do not belong together, they are two pull requests.

Never edit `CHANGELOG.md` directly. It is assembled from `changelog.d/` by
`towncrier build` when a release is cut. Editing it from a feature branch is
what used to make every other open PR conflict, which is the whole reason for
the split. The leading `+` in the filename is required: it keeps filenames
unique so two PRs citing the same ticket cannot collide.
