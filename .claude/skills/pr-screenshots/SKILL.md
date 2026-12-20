---
name: pr-screenshots
description: Use when opening or updating a pull request that touches the UI (.axaml or a view), or when regenerating README or Play listing screenshots - renders phone-size PNGs and attaches them with gh.
---

# PR screenshots

Moved from `AGENTS.md`, which keeps the one-line rule.

Every PR that touches the UI must include screenshots. The flow is:

1. Render the affected view(s) to PNG at phone size using the headless Skia
   harness in `tests/FwAssist.Acceptance.Tests` (`PhoneRender` +
   `Window.CaptureRenderedFrame()` — `UseHeadlessDrawing = false` so embedded
   fonts rasterize). `make phone-screenshots` renders `DemoFlowRenderTests`
   into `out/phone-screenshots/`.
2. Attach the PNGs directly with `gh`'s `--attach` flag — no manual pasting
   needed. It uploads to `github.com/user-attachments/assets` (the same
   pipeline the web UI's drag-and-drop uses) and rewrites any
   `![alt](./path.png)` reference in the body to point at the uploaded asset:
   - New PR: `gh pr create --attach './before.png#Before' --attach './after.png#After'`
   - Existing PR body: `gh pr edit <number> --attach './screenshot.png#Alt text'`
   - PR comment: `gh pr comment <number> --attach './screenshot.png#Alt text'`

   If `gh` refuses the upload, drag the PNGs into the pull request's
   description in the web UI instead; it is the same pipeline.
3. Link each image to its own asset URL. GitHub renders a bare
   `![alt](https://github.com/user-attachments/assets/<id>)` with a
   click-through link to `private-user-images.githubusercontent.com` whose
   token expires five minutes after the page loads, so opening a screenshot
   full size later shows a 404. Wrapped as `[![alt](U)](U)`, the link stays on
   `github.com/user-attachments/assets/<id>`, which signs a fresh URL on
   every click:

   ```bash
   gh pr view <number> --json body --jq .body \
     | perl -0pe 's{(?<!\[)!\[([^\]]*)\]\((https://github\.com/user-attachments/assets/[0-9a-f-]+)\)}{[![$1]($2)]($2)}g' \
     > body.md && gh pr edit <number> --body-file body.md
   ```

For UI changes, provide a before/after pair. The render harness files are
diagnostic-only and should not be committed unless they double as a real test.

The README's screenshots come from one such test, `DemoFlowRenderTests`:
regenerate them with `make screenshots` whenever a view they show changes, and
the Play listing's with `make play-screenshots`. A new helper adds its page to
that test.
