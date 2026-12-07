using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 連鎖で買う可能性のあるパーツの一覧(マザボ・メモリ・電源・ケース)。
/// 段階8で DB から読み込んで作る。テストでは手で作って渡す。
/// 価格の記録がないパーツが混ざっていてもよい(選ぶときに除く)。
/// </summary>
public class PartCatalog
{
    public List<Motherboard> Motherboards { get; set; } = new();
    public List<Memory> Memories { get; set; } = new();
    public List<PowerSupply> PowerSupplies { get; set; } = new();
    public List<PcCase> Cases { get; set; } = new();
}
