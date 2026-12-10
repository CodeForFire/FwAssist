using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;

namespace FwAssist.AppLogic.Tests;

internal sealed class TestModule(string id, string title, HelperCategory? category = null) : IHelperModule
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
        return new Page();
    }

    /// <summary>The page this module's helper shows; counts how often the user came to it and left it, and keeps the texts shared to it.</summary>
    internal sealed class Page : ObservableObject, IHelperPage, ISharedTextReceiver
    {
        public int Entered { get; private set; }

        public List<string> Received { get; } = [];

        public void ReceiveSharedText(string text) => Received.Add(text);

        public int Left { get; private set; }

        public void Enter() => Entered++;

        public void Leave() => Left++;
    }
}
