namespace PcUpgradeChecker.Web.Logic;

/// <summary>パーツの種類。「どの種類を交換する必要があるか」を表すのに使う。</summary>
public enum PartType
{
    Cpu,
    Gpu,
    Motherboard,
    Memory,
    PowerSupply,
    Case,
}

/// <summary>PartType を画面に出すための日本語名に変える。</summary>
public static class PartTypeNames
{
    public static string ToJapanese(PartType partType)
    {
        return partType switch
        {
            PartType.Cpu => "CPU",
            PartType.Gpu => "グラボ",
            PartType.Motherboard => "マザボ",
            PartType.Memory => "メモリ",
            PartType.PowerSupply => "電源",
            PartType.Case => "ケース",
            _ => partType.ToString(),
        };
    }
}
