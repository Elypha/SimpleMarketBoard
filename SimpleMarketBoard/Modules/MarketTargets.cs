using Lumina.Excel.Sheets;
using SimpleMarketBoard.Assets;
using SimpleMarketBoard.Configuration;

namespace SimpleMarketBoard.Modules;

public static class MarketTargets
{
    public sealed record DataCentreGroup(string Name, IReadOnlyList<string> Worlds);
    public sealed record RegionGroup(uint RegionId, string Name, IReadOnlyList<DataCentreGroup> DataCentres);

    private static readonly Lazy<IReadOnlyList<RegionGroup>> RegionGroupList = new(BuildRegionGroups);
    private static readonly Lazy<IReadOnlyList<string>> RegionList = new(() => RegionGroupList.Value
        .Select(r => r.Name)
        .ToList());
    private static readonly Lazy<IReadOnlyList<string>> DataCentreList = new(() => RegionGroupList.Value
        .SelectMany(r => r.DataCentres)
        .Select(dc => dc.Name)
        .OrderBy(x => x, StringComparer.Ordinal)
        .ToList());
    private static readonly Lazy<IReadOnlyList<string>> WorldList = new(() => RegionGroupList.Value
        .SelectMany(r => r.DataCentres)
        .SelectMany(dc => dc.Worlds)
        .OrderBy(x => x, StringComparer.Ordinal)
        .ToList());

    public static IReadOnlyList<RegionGroup> RegionGroups => RegionGroupList.Value;
    public static IReadOnlyList<string> Regions => RegionList.Value;
    public static IReadOnlyList<string> DataCentres => DataCentreList.Value;
    public static IReadOnlyList<string> Worlds => WorldList.Value;

    public static string FromWorld(World world) => world.Name.ToString();

    public static bool TryGetLogicalDataCentre(World world, out WorldDCGroupType dataCentre)
    {
        // World.DataCenter points to the first DC per region now, Unknown0 has the logical DC
        var row = Data.WorldDcGroupTypeSheet.GetRowOrDefault(world.Unknown0);
        if (row is { RowId: > 0 } value && !value.Name.IsEmpty)
        {
            dataCentre = value;
            return true;
        }

        if (world.DataCenter.RowId > 0)
        {
            var fallback = world.DataCenter.Value;
            if (!fallback.Name.IsEmpty)
            {
                dataCentre = fallback;
                return true;
            }
        }

        dataCentre = default;
        return false;
    }

    public static string FromDataCentre(World world) =>
        TryGetLogicalDataCentre(world, out var dc) ? dc.Name.ToString() : world.DataCenter.Value.Name.ToString();

    public static string FromRegion(World world) =>
        TryGetLogicalDataCentre(world, out var dc) ? FromRegion(dc) : FromRegion(world.DataCenter.Value);

    public static string FromRegion(WorldDCGroupType dataCentre)
    {
        var region = dataCentre.Region;
        return region.RowId switch
        {
            1 => "Japan",
            2 => "North-America",
            3 => "Europe",
            4 => "Oceania",
            _ => region.Value.Name.ToString(),
        };
    }

    public static string ResolveDefault(World baseWorld, TargetScope scope) => scope switch
    {
        TargetScope.Region => FromRegion(baseWorld),
        TargetScope.DataCentre => FromDataCentre(baseWorld),
        TargetScope.World => FromWorld(baseWorld),
        _ => FromRegion(baseWorld),
    };

    public static string? Resolve(string input)
    {
        var trimmed = input.Trim();
        if (trimmed.Length == 0) return null;

        return Regions.Concat(DataCentres).Concat(Worlds).FirstOrDefault(x => Same(x, trimmed));
    }

    public static bool TryResolveWorld(string input, out World world)
    {
        var trimmed = input.Trim();
        if (trimmed.Length > 0)
        {
            foreach (var row in Data.WorldSheet)
            {
                if (!row.IsPublic) continue;
                if (Same(row.Name.ToString(), trimmed))
                {
                    world = row;
                    return true;
                }
            }
        }

        world = default;
        return false;
    }

    public static List<string> NormaliseFavourites(IEnumerable<string> inputs)
    {
        var result = new List<string>();
        foreach (var raw in inputs)
        {
            var trimmed = (raw ?? "").Trim();
            if (trimmed.Length == 0) continue;

            // keep unrecognised names intact
            var canonical = Resolve(trimmed) ?? trimmed;
            if (result.All(x => !Same(x, canonical)))
            {
                result.Add(canonical);
            }
        }

        return result;
    }

    public static bool Same(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    private static IReadOnlyList<RegionGroup> BuildRegionGroups()
    {
        var byRegion = new Dictionary<uint, (string Name, Dictionary<uint, (string Name, List<string> Worlds)> DataCentres)>();

        foreach (var world in Data.WorldSheet)
        {
            if (!world.IsPublic) continue;
            if (!TryGetLogicalDataCentre(world, out var dc)) continue;

            var regionId = dc.Region.RowId;
            var regionName = FromRegion(dc);
            if (!byRegion.TryGetValue(regionId, out var regionEntry))
            {
                regionEntry = (regionName, new Dictionary<uint, (string, List<string>)>());
                byRegion[regionId] = regionEntry;
            }

            if (!regionEntry.DataCentres.TryGetValue(dc.RowId, out var dcEntry))
            {
                dcEntry = (dc.Name.ToString(), []);
                regionEntry.DataCentres[dc.RowId] = dcEntry;
            }

            dcEntry.Worlds.Add(FromWorld(world));
        }

        return byRegion
            .OrderBy(r => r.Key)
            .Select(r => new RegionGroup(
                r.Key,
                r.Value.Name,
                r.Value.DataCentres.Values
                    .OrderBy(dc => dc.Name, StringComparer.Ordinal)
                    .Select(dc => new DataCentreGroup(
                        dc.Name,
                        dc.Worlds.OrderBy(w => w, StringComparer.Ordinal).ToList()))
                    .ToList()))
            .ToList();
    }
}
