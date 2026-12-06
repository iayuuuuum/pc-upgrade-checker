using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Data;

/// <summary>
/// シードデータの JSON ファイル1つ分の形(Data/Seed/*.json)。
/// TPart には Cpu や Gpu などのパーツの種類が入る。
/// </summary>
public class SeedFile<TPart> where TPart : Part
{
    /// <summary>このファイルの価格がいつ時点のものか。</summary>
    public DateOnly RecordedOn { get; set; }

    /// <summary>価格の出どころ(例:「手入力」)。</summary>
    public string Source { get; set; } = "";

    /// <summary>登録するパーツの一覧。</summary>
    public List<SeedItem<TPart>> Items { get; set; } = new();
}

/// <summary>
/// JSON の Items の1行分。パーツの情報と、その価格を組にしたもの。
/// 価格は DB では別のテーブル(PriceRecords)なので、Part の外に置いている。
/// </summary>
public class SeedItem<TPart> where TPart : Part
{
    /// <summary>価格(円)。null のときは価格の記録を作らない(=入力専用になる)。</summary>
    public int? PriceYen { get; set; }

    /// <summary>パーツの情報。JSON の項目名は C# のクラス(Cpu など)のプロパティ名と同じ。</summary>
    public TPart Part { get; set; } = null!;
}
