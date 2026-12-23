using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Testing;

/// <summary>Takes a new shell past the disclaimer of the first start (#279), as a user does.</summary>
internal static class ShellPastDisclaimer
{
    public static ShellViewModel PastDisclaimer(this ShellViewModel shell)
    {
        if (shell.Current is DisclaimerViewModel disclaimer)
        {
            disclaimer.IsConfirmed = true;
            disclaimer.AcceptCommand.Execute(null);
        }

        return shell;
    }
}
