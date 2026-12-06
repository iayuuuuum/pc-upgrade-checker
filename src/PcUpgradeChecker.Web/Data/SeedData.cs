using System.Text.Json;
using System.Text.Json.Serialization;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Data;

/// <summary>
/// 起動時に、DB が空ならシードデータ(Data/Seed/*.json)を入れる。
/// データを JSON に分けているのは、価格の更新でコードやマイグレーションを触らずに済ませるため。
/// </summary>
public static class SeedData
{
    // JSON を C# のクラスに変換するときの設定。
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        // enum(Socket・MemoryType)を "AM4" のような文字列で読む。
        // "AM6" のような存在しない値はエラーになるので、書き間違いに気づける。
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },

        // クラスにない項目名(例:"MaxPowerWW")があったらエラーにする。
        // 書き間違いのまま、その値が静かに 0 として入るのを防ぐため。
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    /// <summary>
    /// DB にパーツが1つもなければ、シードデータを入れる。
    /// すでに入っていれば何もしない(2回目以降の起動で二重に入らないようにするため)。
    /// </summary>
    /// <param name="db">DB</param>
    /// <param name="seedFolder">JSON ファイルが置いてあるフォルダ</param>
    public static void AddIfEmpty(AppDbContext db, string seedFolder)
    {
        if (db.Parts.Any())
        {
            return;
        }

        AddParts<Cpu>(db, Path.Combine(seedFolder, "cpus.json"));
        AddParts<Gpu>(db, Path.Combine(seedFolder, "gpus.json"));
        AddParts<Motherboard>(db, Path.Combine(seedFolder, "motherboards.json"));
        AddParts<Memory>(db, Path.Combine(seedFolder, "memories.json"));
        AddParts<PowerSupply>(db, Path.Combine(seedFolder, "powersupplies.json"));
        AddParts<PcCase>(db, Path.Combine(seedFolder, "cases.json"));

        // 6種類をまとめて1回で保存する。
        // 途中のファイルでエラーになったときに、データが中途半端に入らないようにするため。
        db.SaveChanges();
    }

    /// <summary>
    /// JSON ファイル1つを読み、パーツと価格の記録を DB に追加する(保存はまだしない)。
    /// TPart には Cpu や Gpu などのパーツの種類が入る。
    /// </summary>
    private static void AddParts<TPart>(AppDbContext db, string filePath) where TPart : Part
    {
        string json = File.ReadAllText(filePath);
        SeedFile<TPart> seedFile = JsonSerializer.Deserialize<SeedFile<TPart>>(json, JsonOptions)
            ?? throw new InvalidOperationException($"{filePath} が読めませんでした。");

        foreach (SeedItem<TPart> item in seedFile.Items)
        {
            TPart part = item.Part;

            // 価格があるときだけ、価格の記録を作る。
            // 価格がない(null)パーツは記録なし=入力専用になり、候補には出ない。
            if (item.PriceYen != null)
            {
                part.PriceRecords.Add(new PriceRecord
                {
                    PriceYen = item.PriceYen.Value,
                    RecordedOn = seedFile.RecordedOn,
                    Source = seedFile.Source,
                });
            }

            // パーツを追加すると、PriceRecords に入れた価格の記録も一緒に追加される。
            db.Parts.Add(part);
        }
    }
}
