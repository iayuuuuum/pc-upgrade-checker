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
