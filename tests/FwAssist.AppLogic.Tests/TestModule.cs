using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Referenz;

namespace FwAssist.AppLogic.Tests;

internal sealed class TestModule(string id, string title, HelperCategory? category = null, IReadOnlyList<Abkuerzung>? abkuerzungen = null) : IHelperModule
{
    public int Created { get; private set; }

    /// <summary>What the shell handed the helper when it created its page; null before that.</summary>
    public HelperServices? Services { get; private set; }

    public string Id => id;

    public string Title => title;

    public string Summary => "Zum Testen.";

    public HelperCategory Category => category ?? HelperCategory.Allgemein;

    public string IconPathData => "M0,0 H24 V24 H0 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        Created++;
        Services = services;
        return abkuerzungen is null ? new Page() : new PageMitAbkuerzungen(abkuerzungen);
    }

    /// <summary>A page with two tabs, Eins and Zwei, and abbreviations on them.</summary>
    internal sealed class PageMitAbkuerzungen(IReadOnlyList<Abkuerzung> abkuerzungen) : ObservableObject, IMitAbkuerzungen
    {
        public IReadOnlyList<Abkuerzung> Abkuerzungen => abkuerzungen;

        public string? AktuelleSeite { get; set; } = "Eins";
    }

    /// <summary>The page this module's helper shows; counts how often the user came to it and left it.</summary>
    internal sealed class Page : ObservableObject, IHelperPage
    {
        public int Entered { get; private set; }

        public int Left { get; private set; }

        public void Enter() => Entered++;

        /// <summary>Something is open on the page that Back closes before it leaves.</summary>
        public bool HasSomethingOpen { get; set; }

        public void Leave() => Left++;

        public bool TryGoBack()
        {
            var closed = HasSomethingOpen;
            HasSomethingOpen = false;
            return closed;
        }
    }
}
