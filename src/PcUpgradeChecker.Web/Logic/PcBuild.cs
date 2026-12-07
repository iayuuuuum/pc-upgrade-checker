using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// PC 1台分の構成(6種類のパーツの組み合わせ)。
/// ユーザーの構成は DB に保存しない(設計.md 8.2)ので、Models ではなく判定ロジック側に置いている。
/// </summary>
public class PcBuild
{
    public required Cpu Cpu { get; set; }
    public required Motherboard Motherboard { get; set; }
    public required Memory Memory { get; set; }
    public required Gpu Gpu { get; set; }
    public required PowerSupply PowerSupply { get; set; }

    /// <summary>ケース。ユーザーが「分からない」を選んだときは null。</summary>
    public PcCase? Case { get; set; }
}
