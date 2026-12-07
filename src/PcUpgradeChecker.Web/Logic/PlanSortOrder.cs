namespace PcUpgradeChecker.Web.Logic;

/// <summary>②診断結果の候補一覧の並べ方。</summary>
public enum PlanSortOrder
{
    /// <summary>総額の安い順。</summary>
    TotalPrice,

    /// <summary>コスパ(1万円あたりの性能の伸び)の良い順。</summary>
    CostPerformance,
}
