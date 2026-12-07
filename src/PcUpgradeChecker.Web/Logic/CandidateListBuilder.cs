using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 替えたい種類(CPU / グラボ)の候補を全部集め、候補ごとの交換プランを作って総額順に並べる。
/// 候補の絞り込みとプラン作りは UpgradePlanner に任せ、このクラスは「まとめて作って並べる」だけを行う。
/// </summary>
public class CandidateListBuilder
{
    private readonly UpgradePlanner _planner;

    public CandidateListBuilder(UpgradePlanner planner)
    {
        _planner = planner;
    }

    /// <summary>CPU を替える候補のプランを、総額の安い順に並べて返す。候補がなければ空のリスト。</summary>
    public List<UpgradePlan> BuildCpuPlans(PcBuild currentBuild, IEnumerable<Cpu> allCpus, PartCatalog catalog)
    {
        var plans = new List<UpgradePlan>();
        foreach (var cpu in _planner.FindCpuCandidates(currentBuild.Cpu, allCpus))
        {
            plans.Add(_planner.CreateCpuPlan(currentBuild, cpu, catalog));
        }
        return SortByTotalPrice(plans);
    }

    /// <summary>グラボを替える候補のプランを、総額の安い順に並べて返す。候補がなければ空のリスト。</summary>
    public List<UpgradePlan> BuildGpuPlans(PcBuild currentBuild, IEnumerable<Gpu> allGpus, PartCatalog catalog)
    {
        var plans = new List<UpgradePlan>();
        foreach (var gpu in _planner.FindGpuCandidates(currentBuild.Gpu, allGpus))
        {
            plans.Add(_planner.CreateGpuPlan(currentBuild, gpu, catalog));
        }
        return SortByTotalPrice(plans);
    }

    /// <summary>
    /// 総額の安い順に並べる。
    /// ただし、合う製品が未登録のパーツがあるプランは最後に回す。
    /// 未登録の分の価格が総額に入っておらず、実際より安く見えてしまうため。
    /// 総額が同じときは、元の並び(DB の登録順)のまま。
    /// </summary>
    public static List<UpgradePlan> SortByTotalPrice(IEnumerable<UpgradePlan> plans)
    {
        return plans
            .OrderBy(plan => plan.MissingPartTypes.Count > 0) // false(未登録なし)が先、true が後
            .ThenBy(plan => plan.TotalPriceYen)
            .ToList();
    }
}
