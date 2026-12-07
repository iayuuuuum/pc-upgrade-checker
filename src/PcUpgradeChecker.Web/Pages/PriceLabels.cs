using PcUpgradeChecker.Web.Logic;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Pages;

/// <summary>
/// 価格の表示の仕方(設計.md 7.1)をまとめる。②診断結果・③候補の詳細・④パーツ一覧で同じ書き方にするため。
/// </summary>
public static class PriceLabels
{
    /// <summary>
    /// 価格の時点の表示(例:「2026年12月」)。価格の記録の日付から作る。
    /// 記録の月がばらばらなら「2026年11月〜2026年12月」のように範囲で出す。
    /// </summary>
    public static string FormatMonth(IEnumerable<PlanItem> items)
    {
        var dates = items.Select(item => item.PriceRecordedOn).ToList();
        if (dates.Count == 0)
        {
            return "";
        }

        string oldest = dates.Min().ToString("yyyy年M月");
        string newest = dates.Max().ToString("yyyy年M月");
        return oldest == newest ? newest : $"{oldest}〜{newest}";
    }

    /// <summary>
    /// 価格1つ分の表示。どちらにするかはパーツの種類で決まる(テーブルに列は足さない)。
    /// CPU・グラボ(製品):「約41,000円(2026年12月時点の目安)」
    /// それ以外(規格の代表):「約19,800円〜(相場の目安)」
    /// </summary>
    public static string FormatPrice(PartType partType, int priceYen, DateOnly recordedOn)
    {
        if (IsProduct(partType))
        {
            return $"約{priceYen:N0}円({recordedOn:yyyy年M月}時点の目安)";
        }
        return $"約{priceYen:N0}円〜(相場の目安)";
    }

    /// <summary>②③の内訳の1行の価格の表示。</summary>
    public static string FormatItemPrice(PlanItem item)
    {
        return FormatPrice(item.PartType, item.PriceYen, item.PriceRecordedOn);
    }

    /// <summary>
    /// ④パーツ一覧の価格の表示。いちばん新しい価格の記録を使う。
    /// 記録がない(入力専用の)パーツは「価格なし(生産終了など)」。
    /// </summary>
    public static string FormatPartPrice(PartType partType, Part part)
    {
        var latest = PriceLookup.GetLatest(part);
        if (latest == null)
        {
            return "価格なし(生産終了など)";
        }
        return FormatPrice(partType, latest.PriceYen, latest.RecordedOn);
    }

    /// <summary>製品で登録している種類(CPU・グラボ)なら true。それ以外は規格の代表。</summary>
    public static bool IsProduct(PartType partType)
    {
        return partType == PartType.Cpu || partType == PartType.Gpu;
    }
}
