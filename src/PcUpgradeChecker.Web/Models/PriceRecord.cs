namespace PcUpgradeChecker.Web.Models;

/// <summary>
/// 価格の記録。DB では PriceRecords テーブルになる。
/// 価格は上書きせず、記録を追加していく。「今の価格」はいちばん新しい記録を使う。
/// </summary>
public class PriceRecord
{
    public int Id { get; set; }

    /// <summary>どのパーツの価格か(Parts.Id への外部キー)。</summary>
    public int PartId { get; set; }

    /// <summary>PartId が指すパーツ本体。EF Core が DB から読み込んで入れる。</summary>
    public Part Part { get; set; } = null!;

    /// <summary>価格(円)。</summary>
    public int PriceYen { get; set; }

    /// <summary>いつ時点の価格か(日付だけで、時刻は持たない)。</summary>
    public DateOnly RecordedOn { get; set; }

    /// <summary>価格の出どころ。最初は「手入力」、あとで「楽天」「Yahoo!」。</summary>
    public string Source { get; set; } = "";
}
