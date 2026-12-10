using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PcUpgradeChecker.Web.Data;
using PcUpgradeChecker.Web.Logic;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// DB(SQLite)の接続文字列を appsettings.json の ConnectionStrings:Default から読む。
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("appsettings.json に ConnectionStrings:Default がありません。");

// DB ファイルの場所を、アプリの基準フォルダ(ContentRootPath)からの絶対パスに直す。
// 相対パスのままだと、コマンドを実行したフォルダによって別のファイルを見てしまうため。
var sqliteSettings = new SqliteConnectionStringBuilder(connectionString);
sqliteSettings.DataSource = Path.Combine(builder.Environment.ContentRootPath, sqliteSettings.DataSource);

// DB を使えるように登録する。
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(sqliteSettings.ToString()));

// 互換性チェックの設定値を appsettings.json の "Compatibility" から読み、判定のクラスと一緒に登録する。
// 登録しておくと、段階8で画面のクラスから受け取って使える。
var compatibilitySettings = builder.Configuration.GetSection("Compatibility").Get<CompatibilitySettings>()
    ?? throw new InvalidOperationException("appsettings.json に Compatibility がありません。");
builder.Services.AddSingleton(compatibilitySettings);
builder.Services.AddSingleton<CompatibilityChecker>();
builder.Services.AddSingleton<UpgradePlanner>();
builder.Services.AddSingleton<CandidateListBuilder>();

// DB からパーツを読むクラス。DB(AppDbContext)はリクエストごとに作られるので、
// それを使うこのクラスも AddScoped(リクエストごとに1つ)で登録する。
builder.Services.AddScoped<CatalogLoader>();

// 性能の計算の設定(正規化の基準製品、ボトルネックのしきい値)を appsettings.json の "Performance" から読む。
var performanceSettings = builder.Configuration.GetSection("Performance").Get<PerformanceSettings>()
    ?? throw new InvalidOperationException("appsettings.json に Performance がありません。");
// 画面で「点数は◯◯を100とした値」と基準製品の名前を出すために、設定そのものも登録する
builder.Services.AddSingleton(performanceSettings);

// 性能の計算のクラスは、基準製品の性能スコアを DB から読んで作る。
// 最初に使われたとき1回だけ作り、あとは同じものを使い回す(AddSingleton)。
builder.Services.AddSingleton(serviceProvider =>
{
    using var scope = serviceProvider.CreateScope();
    var loader = scope.ServiceProvider.GetRequiredService<CatalogLoader>();
    return loader.CreatePerformanceCalculator(performanceSettings);
});

var app = builder.Build();

// 起動時に、まだ DB に反映していないマイグレーションがあれば反映する(DB ファイルがなければ作る)。
// これで `dotnet ef database update` を忘れても、起動するだけでテーブルがそろう。
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    // DB が空なら、Data/Seed/ の JSON からパーツと価格を入れる(入っていれば何もしない)。
    var seedFolder = Path.Combine(app.Environment.ContentRootPath, "Data", "Seed");
    SeedData.AddIfEmpty(db, seedFolder);
}

// 性能の計算のクラスをここで1回作っておく。基準製品の名前が DB になければ、ここで起動が止まるので、
// 設定の書き間違いに画面を開く前に気づける(シードデータを入れたあとに行う必要がある)。
app.Services.GetRequiredService<PerformanceCalculator>();

// 公開した環境(Development 以外)では、エラーの中身を見せずに日本語のエラーページを出す。
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // HSTS:ブラウザに「このサイトは今後 https だけで開く」と覚えさせる(初期値は30日)
    app.UseHsts();
}

// 存在しない URL(404)などのとき、空白のページではなくエラーページを出す
app.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}");

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
