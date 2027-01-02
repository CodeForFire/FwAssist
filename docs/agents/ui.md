# UI

[AGENTS.md › UI](../../AGENTS.md#ui) points here: these are the rules for every
`.axaml`, theme and view change. The rules that also matter when no view is
touched (offline, Back, process death, screen on, time from the clock, the
check on a device, platform APIs) are in
[AGENTS.md › Mobile](../../AGENTS.md#mobile).

## Mobile

There is no desktop build. Every screen is designed for a phone in portrait
first and checked on a tablet second (`make emulator-tablet`).

- **Gloves and one hand.** Every control is at least 48 dp (`ControlHeight` in
  `Theme/Tokens.axaml`). The primary action sits at the bottom, in thumb reach.
- **Pages of a helper are tabs at the top.** A helper with several pages shows
  them as secondary tabs, text only, the selected one underlined, in the same
  place in every helper: directly under the title bar, outside the scrolling
  content. Every tab stays visible; a strip that does not fit one row at 412 dp
  takes a second. From 600 dp on a strip takes one row, through the theme, so a strip of three tabs
  or more than four sets no `Columns` of its own: a local value wins over the style (#335). Use `Border.tabs` with `RadioButton.tab` from
  `Theme/Styles.axaml`, docked first at the top of the root `DockPanel`, and lay
  the tabs out in a `ctl:TabGrid`, not a `UniformGrid`: it takes fewer columns
  once a label's longest word no longer fits, so a label never breaks inside a
  word at a large text size (#200).
  `TabStripTests` lists every helper that has them (#100).
- **Width.** A page is at most `ContentMaxWidth` wide (640 dp, `Theme/Tokens.axaml`) and sits in
  the middle of a tablet or a phone held sideways; `ShellView` sees to that, a view does not. A
  page that needs the screen, as the Hydrantenkarte does, has the class `wide`.
  A page that lays itself out on a tablet has the class `flaeche` and may be `FlaecheMaxWidth` wide
  (1280 dp); it then sees to it itself that no line of text runs across the whole screen (#335).
  A page with a map lays it out in a `ctl:Kartenteilung`: upright the list and the buttons lie under
  the map, and on a page wider than high they stand to its right, half as wide as the page but at most
  420 dp (#337). Bind the panel's `IsVisible` when it can be empty: the map then takes the whole page. `KartenteilungTests` holds both.
  A Rechner shows its inputs and its results side by side from 840 dp on: its page has the class
  `two-pane` and may then be `TwoPaneMaxWidth` wide, and its form is laid out with the classes
  `form`, `panes`, `inputs` and `results` from `Theme/Styles.axaml`. Below 840 dp it is a column like the
  others, and so is a tab without inputs (`single`, `column`). `RechnerTwoPaneTests` lists every Rechner.
  A Rechner whose page is `wide` for its map, as the Wasserförderung's, sets the same two widths on its settings itself.
  `ContentColumnTests` walks every page (#129).
- **Daylight.** Use the token colours, and never carry meaning by colour alone.
- **Light and dark.** DARSTELLUNG in Einstellungen is SYSTEM, HELL or DUNKEL (`ThemeSection`), and
  SYSTEM follows the phone. Every colour is a key of `Theme/Palette.Dark.axaml` and
  `Theme/Palette.Light.axaml`, which hold the same keys (copies from CodeForFire/brand, see
  [AGENTS.md › Brand files](../../AGENTS.md#brand-files)), and a view takes it through
  `DynamicResource`, never `StaticResource` and never a hex value, or it keeps its colour while
  the page around it changes. What has a colour of its own keeps it in both: a hazard sign, a
  zone of the Dekon-Platz (`Zone…Brush`), the map. `LightThemeTests` and `ThemeContrastTests`
  hold both palettes to the same contrast (#167).
- **Font size.** Android's font size multiplies SCHRIFTGRÖSSE (`TextSizeSection.Scale`, up to
  200 %). A `FontSize` takes a step of the type ramp through `DynamicResource`, a button or row
  gets a `MinHeight`, never a `Height`, and a label wraps. `RENDER_FONTSCALE=1.3` renders every
  page at that size (#129).
  The ramp is in `Theme/Scale.axaml`, a brand copy too. No step of it is below 11, a label or
  section title not below 12, and `TypeScale` holds
  the 11 at KLEIN.
  A drawing is the exception: its labels stand at fixed places in a `Canvas` and keep a fixed
  size. It sits in a `DrawingScroller` (`FwAssist.Ui.Controls`), which shows the whole drawing
  larger by the same scale and lets it scroll sideways once it is wider than the page.
- **Motion.** Android's "Animationen entfernen" reaches the shell as `ShellViewModel.ReduceMotion`,
  and `ShellView` then has the class `reduce-motion`. A new `Transitions` in the theme, or a
  Fluent part that fades or slides on its own, gets its line under that class at the end of
  `Theme/Styles.axaml`; `ReducedMotionTests` walks every page and fails otherwise (#129).
- **No hover, no right click, no keyboard shortcuts.** Nothing may depend on
  them. A long press is not discoverable either; use a visible button.
- **The soft keyboard** lies over the window from Android 15 on: the app is drawn edge to edge and
  `adjustResize` no longer shrinks it, so `ShellView.MakeRoomForKeyboard` ends the page where the
  keyboard begins. Before Android 15 the window shrinks by itself, and the shell must not take the
  keyboard off again (`ShellViewModel.WindowShrinksForKeyboard`). A panel with the
  class `hide-while-typing` is gone while the keyboard is open; a Rechner's ZURÜCKSETZEN sits in one. A form scrolls, so the field being typed into stays visible (#129).

## Material Design

Every screen follows [Material 3](https://m3.material.io/) as far as Avalonia 12 with the Fluent
theme allows: layout, touch targets, typography roles, colour roles, states, motion, components and
accessibility. Where Avalonia cannot do what Material asks, get as close as the theme tokens allow
and name the gap in the pull request.

A concrete rule in this file or in `AGENTS.md` wins over Material, because it encodes what an Einsatz needs: gloves,
daylight, TalkBack. Material fills everything those rules leave open. These deviations are
deliberate, so nobody "fixes" them:

- **Upper-case button labels** (`START`, `ZURÜCKSETZEN`), not Material 3's sentence case.
- **Our own fonts**, Oswald, Barlow and JetBrains Mono, not Roboto.
- **Our own palette**, not dynamic colour (Material You): the two palettes are held to a contrast,
  and a hazard sign or a zone of the Dekon-Platz keeps its colour.
- **No hover, right click or long press**, even where Material offers them (see [Mobile](#mobile)).

Material's concepts map onto what the theme already has. Extend these, do not build a parallel set:

| Material 3 | Here |
|---|---|
| Minimum touch target 48 dp | `ControlHeight` in `Theme/Tokens.axaml` |
| Type scale | the `FontSize…` ramp, through `DynamicResource` |
| Colour roles (surface, primary, error, outline) | `Theme/Palette.Dark.axaml`, `Theme/Palette.Light.axaml`: `Surface…`, `Signal…`, `Error…`, `Hairline`, `BorderStrong` |
| State layers (pressed, focus, selected) | `PressedBrush`, `FocusBrush`, `SelectionBrush` |
| Shape | `RadiusSm`, `RadiusMd`, `RadiusLg` |
| Elevation | `PanelShadow`, `OverlayShadow` |
| Primary tabs | `Border.tabs` with `RadioButton.tab` (see [Mobile](#mobile)) |
| Reduced motion | the `reduce-motion` class |

There is no Material theme package for Avalonia in this app (no `Material.Avalonia`): it would be a
third-party dependency and would end the shared look with Lagebuch. A change to that is its own
decision, in its own pull request.

## Avalonia UI

Use the `avalonia-docs` MCP described in
[AGENTS.md › Avalonia docs MCP](../../AGENTS.md#avalonia-docs-mcp) before reaching for an API from
memory. The rules below are the ones this app has learned the hard way.

- **Compiled bindings are on by default.**
  - Every `.axaml` declares `x:DataType`.
  - `x:CompileBindings="False"` needs a comment saying why.
- **Code-behind is view-only.** It may handle focus and forward events to
  commands. No state and no decisions live in `.axaml.cs`; anything a test
  should cover belongs in the view model.
- **UI text is German and inline.** There are no `.resx` files.
  - Keep wording short and imperative. It is read on a phone, outdoors, often
    with gloves on.
  - Button labels are upper case, as in Lagebuch: `START`, `ZURÜCKSETZEN`.
- **Accessibility:** every icon-only or otherwise text-less control gets an
  `AutomationProperties.Name`. `AutomationPropertiesTests` holds the line.
  - **What changes is said, not marked.** Avalonia's Android backend passes neither
    `AutomationProperties.LiveSetting` nor `HeadingLevel` on to TalkBack (checked up to 12.2.1).
    A result, an error or a status is therefore announced by the view model through
    `HelperServices.ScreenReader` (`IScreenReader`); `AnnounceChanges` and `AnnounceRechner` are
    the two ways in. Never read out what changes every second.
  - **Headings.** The page title is level 1 and a `TextBlock.overline` level 2, through the theme.
    The label of a field looks the same and is none: give it `Classes="overline label"`.
  - **Order.** A screen reader walks the tree as written, so the page is written before a bar
    under it: a `Grid` with rows, not a `DockPanel` with the bar docked first.
  - **One stop per control.** The content of a control with an `AutomationProperties.Name`, such as a
    chip, a row, a tile or a drawing, goes into a `ctl:SilentContent`. Otherwise TalkBack stops on
    each text inside and says it again. `AccessibilityView="Raw"` does not reach Android. A named
    control that is not a button needs a `Background`; `Transparent` will do.
    `AutomationPropertiesTests` walks every page and touches every label the way Android does (#225).
- **Layout traps that have shipped before:**
  - **Content-sized columns over virtualized lists.** A column with
    `MaxWidth` and `HorizontalAlignment="Center"` that contains a
    virtualizing list changes width while the user scrolls. Use `Stretch`
    instead.
  - **`Transparent` gradient stops.** A stop at `Transparent` fades through
    grey. Fade to a zero-alpha stop of the same hue, as `SignalFadedColor`
    in `Theme/Tokens.axaml` does.
  - **Ragged `Auto` columns.** Row `Grid`s inside an `ItemsControl` do not
    share `Auto` widths. Use `Grid.IsSharedSizeScope` with a
    `SharedSizeGroup`.
