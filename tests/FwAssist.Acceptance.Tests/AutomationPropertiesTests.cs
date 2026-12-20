using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;
using FwAssist.Helpers.Dokumente;
using FwAssist.Ui.Controls;

namespace FwAssist.Acceptance.Tests;

// Every control a screen reader cannot name from its own text carries an AutomationProperties.Name
// (AGENTS.md, "Avalonia UI"). Walks every page the app has: home, settings and each helper.
// Button covers ToggleButton and RadioButton, which derive from it: the tabs, the Stoppuhr's
// Vorgaben and the fold-out headings. A ProgressBar counts while hidden too, because the download
// it shows cannot be started from here.
// What is taken out of the screen reader's tree is read as part of its parent, which is named.
public class AutomationPropertiesTests
{
    private static IEnumerable<string> Unnamed(Control root) =>
        root.GetVisualDescendants()
            .OfType<Control>()
            .Where(c => c is ToggleSwitch or TextBox or ProgressBar
                || c.Classes.Contains("drag-handle")
                || (c is Button b && (b.Content is not string text || string.IsNullOrWhiteSpace(text))))
            .Where(c => !c.GetVisualAncestors().OfType<SilentContent>().Any())
            .Where(c => (c.IsEffectivelyVisible || c is ProgressBar) && string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)))
            .Select(c => $"{c.GetType().Name} {c.Name}");

    [AvaloniaFact]
    public void Every_text_less_control_on_every_page_has_an_automation_name()
    {
        var phone = new PhoneRender();
        var problems = new List<string>();

        problems.AddRange(Unnamed(phone.Window).Select(p => "Übersicht: " + p));

        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            problems.AddRange(Unnamed(phone.Window).Select(p => module.Title + ": " + p));
        }

        phone.Shell.GoHome();
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        problems.AddRange(Unnamed(phone.Window).Select(p => "Einstellungen: " + p));

        phone.Shell.GoHome();
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        PhoneRender.Settle();
        problems.AddRange(Unnamed(phone.Window).Select(p => "Info: " + p));

        // The LIZENZEN section folded out, with a text open (#42).
        var licences = phone.Window.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Name == "LicencesToggle");
        licences.IsChecked = true;
        PhoneRender.Settle();
        phone.Window.GetVisualDescendants().OfType<ToggleButton>().First(b => b.Name != "LicencesToggle").IsChecked = true;
        PhoneRender.Settle();
        problems.AddRange(Unnamed(phone.Window).Select(p => "Info, Lizenzen: " + p));

        Assert.Empty(problems);
    }

    // The control types Avalonia's Android backend does not hand a finger on to (AvaloniaAccessHelper,
    // 12.2.1): a hit on a child of one of these stays on the child.
    private static readonly HashSet<AutomationControlType> ContainerTypes =
    [
        AutomationControlType.Calendar, AutomationControlType.ComboBoxItem, AutomationControlType.Custom,
        AutomationControlType.DataGrid, AutomationControlType.DataItem, AutomationControlType.Document,
        AutomationControlType.Expander, AutomationControlType.Group, AutomationControlType.List,
        AutomationControlType.ListItem, AutomationControlType.Menu, AutomationControlType.MenuBar,
        AutomationControlType.MenuItem, AutomationControlType.None, AutomationControlType.Pane,
        AutomationControlType.ScrollViewer, AutomationControlType.SplitButton, AutomationControlType.Tab,
        AutomationControlType.TabItem, AutomationControlType.Table, AutomationControlType.TitleBar,
        AutomationControlType.ToolBar, AutomationControlType.Tree,
    ];

    // The nearest control around a label that a screen reader reads by its name.
    private static Control? NamedAround(TextBlock text) =>
        text.GetVisualAncestors().OfType<Control>()
            .FirstOrDefault(c => c is not TextBox && !string.IsNullOrWhiteSpace(AutomationProperties.GetName(c)));

    private static string Describe(Control? touched) => touched switch
    {
        null => "nothing",
        TextBlock t => $"the text \"{t.Text}\" itself",
        _ => $"{touched.GetType().Name} \"{AutomationProperties.GetName(touched)}\"",
    };

    // Hit testing sees what the last frame drew; a headless window draws only when asked to.
    private static void Render(Control root)
    {
        if (root is TopLevel top)
        {
            using (top.CaptureRenderedFrame())
            {
                // Only the frame is wanted, not its picture.
            }
        }
    }

    // What TalkBack reads under a finger, found as Avalonia's Android backend finds it: the control
    // GetVisualAt hits, its parent when that is no container, then up to the first node TalkBack
    // reads: a control element, or a node with a name. A named Border has a NoneAutomationPeer,
    // which is no control element, and TalkBack still reads it by its name.
    private static Control? Touched(Visual root, Control target)
    {
        var centre = target.TranslatePoint(new Point(target.Bounds.Width / 2, target.Bounds.Height / 2), root);
        var hit = centre is null ? null : root.GetVisualAt(centre.Value)?.FindAncestorOfType<Control>(includeSelf: true);
        if (hit is null)
        {
            return null;
        }

        var peer = ControlAutomationPeer.CreatePeerForElement(hit);
        if (peer.GetParent() is { } parent && !ContainerTypes.Contains(parent.GetAutomationControlType()))
        {
            peer = parent;
        }

        while (!peer.IsControlElement() && string.IsNullOrWhiteSpace(peer.GetName()) && peer.GetParent() is { } up)
        {
            peer = up;
        }

        return (peer as ControlAutomationPeer)?.Owner;
    }

    // Avalonia's Android backend builds TalkBack's tree from AutomationPeer.GetChildren() and finds
    // the node under a finger with GetVisualAt; it ignores AccessibilityView and IsHitTestVisible
    // (checked up to 12.2.1). A text inside a named control was therefore a stop of its own that
    // said the name again (#225). Walks the peers and touches every such text as Android does.
    private static List<string> ReadTwice(Control root)
    {
        var problems = new List<string>();

        void Walk(AutomationPeer peer, Control? named)
        {
            var owner = (peer as ControlAutomationPeer)?.Owner;
            if (named is not null && owner is TextBlock { IsEffectivelyVisible: true } text && !string.IsNullOrWhiteSpace(text.Text))
            {
                problems.Add($"{named.GetType().Name} \"{AutomationProperties.GetName(named)}\" has the node \"{text.Text}\"");
            }

            var inside = named ?? (owner is not null and not TextBox && !string.IsNullOrWhiteSpace(AutomationProperties.GetName(owner)) ? owner : null);
            foreach (var child in peer.GetChildren())
            {
                Walk(child, inside);
            }
        }

        Walk(ControlAutomationPeer.CreatePeerForElement(root), null);

        // Every label inside a named control, brought into view first, has to read the nearest
        // named control around it: not itself, not something else, and not nothing.
        var labels = root.GetVisualDescendants().OfType<TextBlock>()
            .Where(t => t.IsEffectivelyVisible && !string.IsNullOrWhiteSpace(t.Text))
            .Select(t => (Text: t, Named: NamedAround(t)))
            .Where(l => l.Named is not null)
            .ToList();
        foreach (var (text, named) in labels)
        {
            text.BringIntoView();
            PhoneRender.Settle();
            Render(root);
            var touched = Touched(root, text);
            problems.AddRange(touched == named
                ? []
                : [$"{named!.GetType().Name} \"{AutomationProperties.GetName(named)}\": a finger on \"{text.Text}\" reads {Describe(touched)}"]);
        }

        return problems;
    }

    [AvaloniaFact]
    public void No_page_gives_a_screen_reader_the_texts_inside_a_named_control()
    {
        var phone = new PhoneRender();
        var problems = new List<string>();

        problems.AddRange(ReadTwice(phone.Window).Select(p => "Übersicht: " + p));
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            problems.AddRange(ReadTwice(phone.Window).Select(p => module.Title + ": " + p));

            // Every tab of the helper, as a tab shows other controls.
            var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab")).ToList();
            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                problems.AddRange(ReadTwice(phone.Window).Select(p => $"{module.Title}, {AutomationProperties.GetName(tab)}: {p}"));
            }

            tabs.FirstOrDefault()?.IsChecked = true;
        }

        phone.Shell.GoHome();
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        problems.AddRange(ReadTwice(phone.Window).Select(p => "Einstellungen: " + p));

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    // A finger on a tile's title or on a drawing's label reads the tile or the drawing (#225).
    [AvaloniaFact]
    public void A_finger_on_a_label_reads_the_named_control_around_it()
    {
        var phone = new PhoneRender();

        var tile = phone.Window.GetVisualDescendants().OfType<Button>().First(b => b.Classes.Contains("tile"));
        Render(phone.Window);
        Assert.Same(tile, Touched(phone.Window, tile.GetVisualDescendants().OfType<TextBlock>().First()));

        phone.Shell.Open("rthlandeplatz");
        PhoneRender.Settle();
        var drawing = phone.Window.GetVisualDescendants().OfType<Control>()
            .First(c => c.GetType().Name.EndsWith("Drawing", StringComparison.Ordinal) && c.IsEffectivelyVisible);
        var label = drawing.GetVisualDescendants().OfType<TextBlock>().First(t => t.IsEffectivelyVisible && t.Bounds.Width > 0);
        Render(phone.Window);
        Assert.Same(drawing, Touched(phone.Window, label));
    }

    // Fluent names the parts of a scroll bar "Line up", "Page up", "Position": TalkBack read them on
    // every page that scrolls (#225).
    [AvaloniaTheory]
    [InlineData(Avalonia.Layout.Orientation.Vertical, "Nach oben", "Seite nach oben", "Seite nach unten", "Nach unten")]
    [InlineData(Avalonia.Layout.Orientation.Horizontal, "Nach links", "Seite nach links", "Seite nach rechts", "Nach rechts")]
    public void A_scroll_bar_names_its_parts_in_german(Avalonia.Layout.Orientation orientation, string lineUp, string pageUp, string pageDown, string lineDown)
    {
        var bar = new ScrollBar { Orientation = orientation, Width = 200, Height = 200, Maximum = 100, ViewportSize = 20, Value = 50, AllowAutoHide = false };
        var window = new Window { Width = 300, Height = 300, Content = bar };
        window.Show();
        PhoneRender.Settle();

        string? Name(string part) =>
            AutomationProperties.GetName(bar.GetVisualDescendants().OfType<RepeatButton>().Single(b => b.Name == part));

        Assert.Equal(lineUp, Name("PART_LineUpButton"));
        Assert.Equal(pageUp, Name("PART_PageUpButton"));
        Assert.Equal(pageDown, Name("PART_PageDownButton"));
        Assert.Equal(lineDown, Name("PART_LineDownButton"));
        Assert.Equal("Bildlaufposition", AutomationProperties.GetName(bar.GetVisualDescendants().OfType<Thumb>().Single()));
        window.Close();
    }

    // A screen reader jumps from heading to heading: the page title, then each section. The label
    // of a field looks like a section's and is none.
    [AvaloniaFact]
    public void Every_page_has_its_title_as_the_first_heading_and_its_sections_below_it()
    {
        var phone = new PhoneRender();
        var problems = new List<string>();
        var sections = 0;
        var fieldLabels = 0;

        void Check(string page)
        {
            PhoneRender.Settle();
            var title = phone.Window.GetVisualDescendants().OfType<TextBlock>().Single(t => t.Name == "PageTitle");
            if (AutomationProperties.GetHeadingLevel(title) != 1)
            {
                problems.Add($"{page}: the title is no heading.");
            }

            foreach (var header in phone.Window.GetVisualDescendants().OfType<ToggleButton>().Where(b => b.Classes.Contains("group-header")))
            {
                sections++;
                if (AutomationProperties.GetHeadingLevel(header) != 2)
                {
                    problems.Add($"{page}: {AutomationProperties.GetName(header)} is no heading.");
                }
            }

            foreach (var line in phone.Window.GetVisualDescendants().OfType<TextBlock>().Where(t => t.Classes.Contains("overline")))
            {
                var isLabel = line.Classes.Contains("label");
                var inHeader = line.GetVisualAncestors().OfType<ToggleButton>().Any(b => b.Classes.Contains("group-header"));
                sections += isLabel || inHeader ? 0 : 1;
                fieldLabels += isLabel ? 1 : 0;
                if (AutomationProperties.GetHeadingLevel(line) != (isLabel || inHeader ? 0 : 2))
                {
                    problems.Add($"{page}: {line.Text} has heading level {AutomationProperties.GetHeadingLevel(line)}.");
                }
            }
        }

        Check("Übersicht");
        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            Check(module.Title);
        }

        phone.Shell.GoHome();
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        Check("Einstellungen");
        phone.Shell.GoHome();
        phone.Shell.Home.OpenAboutCommand.Execute(null);
        Check("Info");

        Assert.Empty(problems);
        Assert.True(sections >= 20, $"Only {sections} sections were found.");
        Assert.True(fieldLabels >= 5, $"Only {fieldLabels} field labels were found.");
    }

    // TalkBack reads a node's name. With the title alone a tile said "Sandsack" and nothing of what
    // the helper is for; its two lines were two more stops that said it again (#129).
    [AvaloniaFact]
    public void A_home_tile_is_read_with_its_summary_and_its_two_lines_are_no_stops_of_their_own()
    {
        var phone = new PhoneRender();

        var tiles = phone.Window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("tile")).ToList();

        Assert.Equal(CompositionRoot.Modules.Count, tiles.Count);
        Assert.All(tiles, tile =>
        {
            var vm = Assert.IsType<HelperTileViewModel>(tile.DataContext);
            Assert.Equal($"{vm.Title}. {vm.Summary}", AutomationProperties.GetName(tile));
            Assert.All(
                tile.GetVisualDescendants().OfType<TextBlock>(),
                line => Assert.Contains(line.GetVisualAncestors(), a => a is SilentContent));
        });
    }

    // The rows of the Dokumente browser are buttons with two lines inside, like a home tile: read
    // as one stop that says both, the lines no stops of their own. The page walk above sees an
    // empty shelf only, so the rows are filled here: two Wehren, then one Wehr, then a folder.
    [AvaloniaFact]
    public void A_dokumente_row_is_read_with_both_its_lines_as_one_stop()
    {
        var phone = new PhoneRender();
        var sync = new DateTimeOffset(2026, 12, 3, 13, 20, 0, TimeSpan.Zero);
        SharedDocument Doc(string path) => new(path, path[(path.LastIndexOf('/') + 1)..], 482_304, sync, "etag", new string('a', 64));
        phone.Documents.Put(new ShelfWehr("muster", new ShareIndex("https://cloud.example.de/s/AAAAAAAAAAAAAAA", "FF Musterstadt", sync, [Doc("Alarmplan.pdf"), Doc("Atemschutz/Plan.pdf")])));
        phone.Documents.Put(new ShelfWehr("beispiel", new ShareIndex("https://cloud.example.org/s/BBBBBBBBBBBBBBB", "FF Beispieldorf", sync, [Doc("Ölspur.pdf")])));
        phone.Shell.Open(DokumenteModule.HelperId);
        PhoneRender.Settle();
        var vm = phone.Window.GetVisualDescendants().Select(c => c.DataContext).OfType<DokumenteViewModel>().First();
        var checkedRows = new List<string>();

        void CheckRows()
        {
            PhoneRender.Settle();
            foreach (var row in phone.Window.GetVisualDescendants().OfType<Button>().Where(b => b.Classes.Contains("entry") && b.IsEffectivelyVisible))
            {
                var expected = row.DataContext switch
                {
                    WehrRow w => w.AccessibleName,
                    DocumentRow d => d.AccessibleName,
                    FolderRow f => f.AccessibleName,
                    _ => vm.UpText,
                };
                Assert.Equal(expected, AutomationProperties.GetName(row));
                Assert.All(
                    row.GetVisualDescendants().OfType<TextBlock>(),
                    line => Assert.Contains(line.GetVisualAncestors(), a => a is SilentContent));
                checkedRows.Add(expected);
            }
        }

        CheckRows();
        vm.OpenWehrCommand.Execute(vm.Wehren.Single(w => w.Name == "FF Musterstadt"));
        CheckRows();
        vm.OpenFolderCommand.Execute(Assert.Single(vm.Folders));
        CheckRows();

        Assert.Contains("FF Musterstadt. 2 Dateien", checkedRows);
        Assert.Contains(checkedRows, r => r.StartsWith("Alarmplan.pdf. ", StringComparison.Ordinal));
        Assert.Contains(checkedRows, r => r.StartsWith("Atemschutz. ", StringComparison.Ordinal));
        Assert.Contains(vm.UpText, checkedRows);
    }

    // Avalonia's Android backend passes no live region on for a text, so what changes on screen is
    // said through IScreenReader, which the shell hands to every helper and to Einstellungen (#129).
    [AvaloniaFact]
    public void A_result_typed_on_the_phone_and_a_stopped_stoppuhr_reach_the_screen_reader()
    {
        var phone = new PhoneRender();
        phone.Shell.Open("sandsack");
        PhoneRender.Settle();
        var fields = phone.Window.GetVisualDescendants().OfType<TextBox>().ToList();
        Assert.Empty(phone.ScreenReader.Said);

        fields[1].Text = "1";
        fields[0].Text = "100";
        PhoneRender.Settle();

        Assert.Equal("Sandsäcke 16.000. Sand 300,0 m³. Sand, nass 600,0 t.", phone.ScreenReader.Said[^1]);

        phone.Shell.Open("stoppuhr");
        PhoneRender.Settle();
        var startStop = phone.Window.GetVisualDescendants().OfType<Button>().Single(b => b.Classes.Contains("signal"));
        startStop.Command?.Execute(null);
        startStop.Command?.Execute(null);

        Assert.Equal(["Stoppuhr läuft.", "Gestoppt bei 00:00"], phone.ScreenReader.SaidAtOnce);
    }

    // A screen reader and a switch walk the tree in the order it is written. A bar docked at the
    // bottom has to be written before the page in a DockPanel, so it was read first (#129).
    [AvaloniaFact]
    public void The_overview_is_read_before_the_bar_at_its_bottom()
    {
        var phone = new PhoneRender();

        var order = phone.Window.GetVisualDescendants().OfType<Button>().ToList();
        var lastTile = order.FindLastIndex(b => b.Classes.Contains("tile"));

        Assert.True(lastTile >= 0);
        Assert.True(order.FindIndex(b => b.Name == "AboutButton") > lastTile, "INFO comes before the tiles.");
        Assert.True(order.FindIndex(b => b.Name == "SettingsButton") > lastTile, "EINSTELLUNGEN comes before the tiles.");
    }

    [AvaloniaTheory]
    [InlineData("sandsack")]
    [InlineData("schaummittel")]
    [InlineData("strahlenschutz")]
    public void A_rechners_form_is_read_before_zuruecksetzen(string helperId)
    {
        var phone = new PhoneRender();
        phone.Shell.Open(helperId);
        PhoneRender.Settle();
        if (helperId == "strahlenschutz")
        {
            // ZURÜCKSETZEN belongs to the TKZ Rechner only.
            phone.Window.GetVisualDescendants().OfType<RadioButton>().Single(r => r.Name == "TkzMode").IsChecked = true;
            PhoneRender.Settle();
        }

        var order = phone.Window.GetVisualDescendants().OfType<Control>().ToList();
        var form = order.FindIndex(c => c.Name == "Form");
        var reset = order.FindIndex(c => c.Name == "ResetButton");

        Assert.True(form >= 0 && reset >= 0);
        Assert.True(order[reset].IsEffectivelyVisible);
        Assert.True(reset > form, "ZURÜCKSETZEN comes before the form.");
    }
}
