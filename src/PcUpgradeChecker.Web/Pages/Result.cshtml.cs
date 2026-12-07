using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ② 診断結果(URL は /Result)。クエリ文字列の Id から今の構成を読み、候補の一覧を総額順に表示する。
/// 判定は Logic/ のクラスに任せ、このクラスは受け取りと表示の準備だけを行う。
/// </summary>
public class ResultModel : PageModel
{
    private readonly CatalogLoader _loader;
    private readonly CandidateListBuilder _candidateListBuilder;

    public ResultModel(CatalogLoader loader, CandidateListBuilder candidateListBuilder)
    {
        _loader = loader;
        _candidateListBuilder = candidateListBuilder;
    }

    // ---- クエリ文字列から受け取る値(①構成入力と同じ名前) ----

    [BindProperty(SupportsGet = true)] public int? CpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MotherboardId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MemoryId { get; set; }
    [BindProperty(SupportsGet = true)] public int? GpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? PowerSupplyId { get; set; }
    [BindProperty(SupportsGet = true)] public int? CaseId { get; set; }
    [BindProperty(SupportsGet = true)] public PartType Target { get; set; } = PartType.Cpu;

    // ---- 画面に出すもの ----

    /// <summary>今の構成。読めなかったときは null。</summary>
    public PcBuild? CurrentBuild { get; private set; }

    /// <summary>選ばれていない、または見つからなかった種類(画面でエラーとして出す)。</summary>
    public List<PartType> NotFoundPartTypes { get; private set; } = new();

    /// <summary>替えたい種類が CPU・グラボ以外だったときのエラー。</summary>
    public string? TargetError { get; private set; }

    /// <summary>候補ごとの交換プラン(総額順)。</summary>
    public List<UpgradePlan> Plans { get; private set; } = new();

    public void OnGet()
    {
        // URL は手で書き換えられるので、CPU・グラボ以外の種類が来ても例外にせずエラー表示にする
        if (Target != PartType.Cpu && Target != PartType.Gpu)
        {
            TargetError = "替えたいパーツは CPU かグラボを選んでください。";
            return;
        }

        var loadResult = _loader.LoadBuild(new BuildSelection
        {
            CpuId = CpuId,
            MotherboardId = MotherboardId,
            MemoryId = MemoryId,
            GpuId = GpuId,
            PowerSupplyId = PowerSupplyId,
            CaseId = CaseId,
        });

        if (loadResult.Build == null)
        {
            NotFoundPartTypes = loadResult.NotFoundPartTypes;
            return;
        }

        CurrentBuild = loadResult.Build;
        var catalog = _loader.LoadCatalog();

        if (Target == PartType.Cpu)
        {
            Plans = _candidateListBuilder.BuildCpuPlans(CurrentBuild, _loader.LoadCpus(), catalog);
        }
        else
        {
            Plans = _candidateListBuilder.BuildGpuPlans(CurrentBuild, _loader.LoadGpus(), catalog);
        }
    }

    /// <summary>
    /// 価格の時点の表示(例:「2026年12月」)。候補の価格の記録の日付から作る。
    /// 記録の月がばらばらなら「2026年11月〜2026年12月」のように範囲で出す。
    /// </summary>
    public string GetPriceMonthLabel()
    {
        var dates = Plans.SelectMany(plan => plan.Items).Select(item => item.PriceRecordedOn).ToList();
        if (dates.Count == 0)
        {
            return "";
        }

        string oldest = dates.Min().ToString("yyyy年M月");
        string newest = dates.Max().ToString("yyyy年M月");
        return oldest == newest ? newest : $"{oldest}〜{newest}";
    }

    /// <summary>「構成を直す」リンクの URL。今の選択をそのまま①構成入力に渡す。</summary>
    public string GetEditUrl()
    {
        return Url.Page("/Index") + Request.QueryString;
    }
}
