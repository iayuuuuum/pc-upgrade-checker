namespace PcUpgradeChecker.Web.Models;

/// <summary>
/// すべてのパーツに共通する情報(親クラス)。DB では Parts テーブルになる。
/// CPU やグラボなどの種類ごとの情報は、このクラスを継承した子クラスに書く。
/// abstract にしているのは、「種類のないパーツ」を作れないようにするため。
/// </summary>
public abstract class Part
{
    /// <summary>主キー。子テーブルの Id もこれと同じ値になる。</summary>
    public int Id { get; set; }

    /// <summary>製品名、または規格の代表名(例:DDR5 32GB(16GB×2))。</summary>
    public string Name { get; set; } = "";

    /// <summary>メーカー。規格の代表は空欄(null)。</summary>
    public string? Maker { get; set; }

    /// <summary>このパーツの価格の履歴。記録がないパーツは「入力専用」として扱う。</summary>
    public List<PriceRecord> PriceRecords { get; set; } = new();
}
