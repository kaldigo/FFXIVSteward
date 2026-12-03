using System.Text.Json;

namespace Steward.Core;

public enum DutyCurrencyKind { None, Protected, Legacy }

public static class DutyCurrency
{
    public const uint LegacyCategory=3000061;
    public const uint Miscellany=61;

    public static IReadOnlyDictionary<uint,uint[]> Load()
    {
        var assembly=typeof(DutyCurrency).Assembly;
        var resource=assembly.GetManifestResourceNames().Single(n=>n.EndsWith("normal-duty-currencies.json",StringComparison.Ordinal));
        using var stream=assembly.GetManifestResourceStream(resource)??throw new InvalidDataException("Missing duty currency index");
        using var data=JsonDocument.Parse(stream);
        var result=new Dictionary<uint,uint[]>();
        foreach(var row in data.RootElement.GetProperty("items").EnumerateArray())
        {
            var values=row.EnumerateArray().Select(v=>v.GetUInt32()).ToArray();
            if(values.Length<2||values.Any(v=>v==0)||values.Skip(1).Distinct().Count()!=values.Length-1||!result.TryAdd(values[0],values[1..]))
                throw new InvalidDataException("Invalid duty currency index");
        }
        return result;
    }

    public static bool IsLegacy(uint currentExpansion,IEnumerable<(uint Expansion,bool Normal,bool Unrestricted)> routes)
    {
        var duties=routes.ToArray();
        return currentExpansion>0&&duties.Length>0&&duties.All(d=>d.Normal&&d.Unrestricted&&d.Expansion<currentExpansion);
    }

    public static bool CanDiscard(ItemFacts item,Decision decision)=>!item.Equipment&&!item.Marketable&&item.NpcPrice==0&&
        item.DutyCurrency==DutyCurrencyKind.Legacy&&decision.Outcome==Outcome.Dispose;
}
