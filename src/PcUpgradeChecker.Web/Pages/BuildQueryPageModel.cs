using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// ①構成入力・②診断結果・③候補の詳細に共通の、URL のクエリ文字列で受け取る値(今の構成と替えたい種類)。
/// 3つの画面で同じ名前を使うので、親クラスにまとめて書き間違いを防ぐ。
/// abstract は「このクラスだけでは画面にならない(継承して使う)」という意味。
/// </summary>
public abstract class BuildQueryPageModel : PageModel
{
    // SupportsGet = true で、URL のクエリ文字列(?CpuId=2 など)から値を受け取る。

    [BindProperty(SupportsGet = true)] public int? CpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MotherboardId { get; set; }
    [BindProperty(SupportsGet = true)] public int? MemoryId { get; set; }
    [BindProperty(SupportsGet = true)] public int? GpuId { get; set; }
    [BindProperty(SupportsGet = true)] public int? PowerSupplyId { get; set; }

    /// <summary>ケース。空欄(null)は「分からない」。</summary>
    [BindProperty(SupportsGet = true)] public int? CaseId { get; set; }

    /// <summary>替えたい種類(おまかせ / CPU / グラボ)。初期値はおまかせ。</summary>
    [BindProperty(SupportsGet = true)] public UpgradeTarget Target { get; set; } = UpgradeTarget.Auto;

    /// <summary>
    /// ②の並べ方。null は「選ばれていない」で、おまかせならコスパ順、手動なら総額順にする。
    /// ③から②に戻ったときも並べ方が変わらないよう、③にも引き継ぐ。
    /// </summary>
    [BindProperty(SupportsGet = true)] public PlanSortOrder? Sort { get; set; }

    /// <summary>
    /// Target と Sort を URL から正しく受け取れたか。
    /// 「?Target=Memory」や「?Sort=9」のように決められていない値が来ると、ASP.NET Core は値を受け取らず、
    /// 初期値(おまかせ など)のまま進めてしまう。黙って別の結果を出さないよう、受け取りに失敗したかを
    /// ModelState(受け取った値の検証結果)で確かめ、画面でエラーにする。
    /// </summary>
    protected bool AreTargetAndSortValid()
    {
        return IsBoundWithoutError(nameof(Target)) && IsBoundWithoutError(nameof(Sort));
    }

    private bool IsBoundWithoutError(string key)
    {
        return !ModelState.TryGetValue(key, out var entry)
            || entry.ValidationState != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid;
    }

    /// <summary>CatalogLoader に渡す形にする。</summary>
    protected BuildSelection ToSelection()
    {
        return new BuildSelection
        {
            CpuId = CpuId,
            MotherboardId = MotherboardId,
            MemoryId = MemoryId,
            GpuId = GpuId,
            PowerSupplyId = PowerSupplyId,
            CaseId = CaseId,
        };
    }

    /// <summary>
    /// 今の選択を、別の画面へのリンクの URL にする(例:/Result?CpuId=2&...)。
    /// extraValues で CandidateId などを足せる。値が null の項目は URL に入らない(CaseId なら「分からない」)。
    /// </summary>
    protected string GetPageUrl(string pageName, object? extraValues = null)
    {
        var values = new RouteValueDictionary
        {
            ["CpuId"] = CpuId,
            ["MotherboardId"] = MotherboardId,
            ["MemoryId"] = MemoryId,
            ["GpuId"] = GpuId,
            ["PowerSupplyId"] = PowerSupplyId,
            ["CaseId"] = CaseId,
            ["Target"] = Target,
            ["Sort"] = Sort,
        };

        // 追加の値(new { CandidateId = 9 } など)を足す
        foreach (var pair in new RouteValueDictionary(extraValues))
        {
            values[pair.Key] = pair.Value;
        }

        return Url.Page(pageName, values) ?? "/";
    }

    /// <summary>「構成を直す」リンクの URL(①構成入力に今の選択を渡す)。</summary>
    public string GetEditUrl() => GetPageUrl("/Index");
}
