using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>パーツの「今の価格」を取り出す。</summary>
public static class PriceLookup
{
    /// <summary>
    /// いちばん新しい価格の記録を返す。記録がない(入力専用の)パーツは null。
    /// 価格は上書きせず履歴として追加していくので、日付がいちばん新しいものを「今の価格」とする(設計.md 7章)。
    /// </summary>
    public static PriceRecord? GetLatest(Part part)
    {
        return part.PriceRecords
            .OrderByDescending(record => record.RecordedOn)
            .FirstOrDefault();
    }

    /// <summary>価格の記録があるか(=候補や連鎖で買うパーツとしてすすめてよいか)。</summary>
    public static bool HasPrice(Part part)
    {
        return part.PriceRecords.Count > 0;
    }
}
