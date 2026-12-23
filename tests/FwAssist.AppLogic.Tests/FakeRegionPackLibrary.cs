using FwAssist.AppLogic.Services.Map;
using FwAssist.AppLogic.Services.Map.Routing;

namespace FwAssist.AppLogic.Tests;

/// <summary>An in-memory Kartenpaket library; nothing is downloaded and no folder is real.</summary>
internal sealed class FakeRegionPackLibrary : IRegionPackLibrary
{
    private readonly List<InstalledRegionPack> _installed = new();

    public event EventHandler? InstalledChanged;

    public IReadOnlyList<RegionPackInfo> Catalogue { get; set; } = [];

    public RegionPackException? Failure { get; set; }

    /// <summary>When set, an install waits for it, so a test can look at the section mid-download.</summary>
    /// <summary>Thrown by <see cref="GetInstalled"/>: the folder of the packs cannot be read.</summary>
    public RegionPackException? InstalledFailure { get; set; }

    public TaskCompletionSource? InstallGate { get; set; }

    /// <summary>When set, fetching the catalogue waits for it.</summary>
    public TaskCompletionSource? CatalogGate { get; set; }

    /// <summary>Called as a removal starts, so a test can look at the section at that moment.</summary>
    public Action? Removing { get; set; }

    public int InstallCount { get; private set; }

    /// <summary>How often the catalogue was asked for: each time is a request to the network.</summary>
    public int CatalogCount { get; private set; }

    /// <summary>Every pack's road graph, as one network whatever window is asked for; a pack missing here has none.</summary>
    public Dictionary<string, RoadNetwork> Roads { get; } = new(StringComparer.Ordinal);

    /// <summary>Every window a road graph was read in, in order.</summary>
    public List<(GeoBox Window, Fortbewegung Mode)> RoadReads { get; } = [];

    /// <summary>When set, reading a road graph waits for it.</summary>
    public TaskCompletionSource? RoadsReadGate { get; set; }

    /// <summary>Every road graph download, by the slug of its pack, in order.</summary>
    public List<string> RoadsInstalls { get; } = [];

    /// <summary>When set, a road graph download fails with it; the pack stays.</summary>
    public RegionPackException? RoadsFailure { get; set; }

    /// <summary>When set, a road graph download waits for it.</summary>
    public TaskCompletionSource? RoadsGate { get; set; }

    /// <summary>Every pack's water points; a pack missing here has none.</summary>
    public Dictionary<string, IReadOnlyList<WaterPoint>> WaterPoints { get; } = new(StringComparer.Ordinal);

    /// <summary>When set, reading water points fails with it: for every pack, or only for <see cref="WaterFailureSlug"/>.</summary>
    public RegionPackException? WaterFailure { get; set; }

    public string? WaterFailureSlug { get; set; }

    public static RegionPackInfo Pack(string slug, string name, int version = 1) =>
        new(name, slug, version, $"https://example.org/{slug}.zip", 16 * 1024 * 1024, new string('a', 64), 10.99, 48.08, 11.41, 48.29, 0, 15, "2026-10-27T20:15:49Z", "© OpenStreetMap contributors");

    /// <summary>A pack whose catalogue entry announces a road graph of 15 MB.</summary>
    public static RegionPackInfo PackWithRoads(string slug, string name, int version = 1) =>
        Pack(slug, name, version) with { Roads = new RegionPackRoads($"https://example.org/{slug}-roads.zip", 15 * 1024 * 1024, new string('b', 64)) };

    public void Preinstall(RegionPackInfo info) => _installed.Add(new InstalledRegionPack(info, Path.Join("regions", info.Slug)));

    /// <summary>A pack whose folder is real, so the view model can read files from it.</summary>
    public void Preinstall(InstalledRegionPack pack) => _installed.Add(pack);

    public async Task<IReadOnlyList<RegionPackInfo>> GetCatalogAsync(CancellationToken cancellationToken = default)
    {
        CatalogCount++;
        if (CatalogGate is { } gate)
        {
            await gate.Task;
        }

        return Failure is { } failure ? throw failure : Catalogue;
    }

    public IReadOnlyList<InstalledRegionPack> GetInstalled() =>
        InstalledFailure is { } failure ? throw failure : _installed.ToList();

    public async Task<InstalledRegionPack> InstallAsync(RegionPackInfo pack, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        InstallCount++;
        progress?.Report(0.5);
        if (InstallGate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        if (Failure is { } failure)
        {
            throw failure;
        }

        _installed.RemoveAll(p => p.Info.Slug == pack.Slug);
        var installed = new InstalledRegionPack(pack, Path.Join("regions", pack.Slug));
        _installed.Add(installed);
        InstalledChanged?.Invoke(this, EventArgs.Empty);
        return installed;
    }

    public async Task<InstalledRegionPack> InstallRoadsAsync(InstalledRegionPack pack, RegionPackRoads roads, IProgress<double>? progress = null, CancellationToken cancellationToken = default)
    {
        RoadsInstalls.Add(pack.Info.Slug);
        progress?.Report(0.5);
        if (RoadsGate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        if (RoadsFailure is { } failure)
        {
            throw failure;
        }

        var index = _installed.FindIndex(p => p.Info.Slug == pack.Info.Slug);
        var installed = _installed[index] with { HasRoads = true };
        _installed[index] = installed;
        InstalledChanged?.Invoke(this, EventArgs.Empty);
        return installed;
    }

    public async Task<RoadNetwork> GetRoadsAsync(InstalledRegionPack pack, GeoBox window, Fortbewegung mode, CancellationToken cancellationToken = default)
    {
        RoadReads.Add((window, mode));
        if (RoadsReadGate is { } gate)
        {
            await gate.Task.WaitAsync(cancellationToken);
        }

        return Roads.TryGetValue(pack.Info.Slug, out var network)
            ? network
            : throw new RegionPackException(RegionPackLibrary.NoRoadsText(pack.Info.Name));
    }

    public Task<IReadOnlyList<WaterPoint>> GetWaterPointsAsync(InstalledRegionPack pack, CancellationToken cancellationToken = default) =>
        WaterFailure is { } failure && (WaterFailureSlug is null || WaterFailureSlug == pack.Info.Slug)
            ? Task.FromException<IReadOnlyList<WaterPoint>>(failure)
            : Task.FromResult(WaterPoints.GetValueOrDefault(pack.Info.Slug) ?? []);

    public void Remove(InstalledRegionPack pack)
    {
        Removing?.Invoke();
        if (Failure is { } failure)
        {
            throw failure;
        }

        _installed.RemoveAll(p => p.Info.Slug == pack.Info.Slug);
        InstalledChanged?.Invoke(this, EventArgs.Empty);
    }
}
