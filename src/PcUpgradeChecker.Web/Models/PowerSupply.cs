namespace PcUpgradeChecker.Web.Models;

/// <summary>電源(規格の代表で登録。例:750W)。DB では PowerSupplies テーブルになる。</summary>
public class PowerSupply : Part
{
    /// <summary>容量(W)。</summary>
    public int CapacityW { get; set; }
}
