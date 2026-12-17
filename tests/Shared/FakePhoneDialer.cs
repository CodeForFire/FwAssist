using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>Records the numbers the app dialled; <see cref="Result"/> decides whether a dialer opens.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakePhoneDialer : IPhoneDialer
{
    private readonly List<Uri> _dialled = [];

    public bool Result { get; set; } = true;

    public IReadOnlyList<Uri> Dialled => _dialled;

    public bool TryDial(Uri telUri)
    {
        _dialled.Add(telUri);
        return Result;
    }
}
