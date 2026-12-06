using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PcUpgradeChecker.Web.Data;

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

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();
