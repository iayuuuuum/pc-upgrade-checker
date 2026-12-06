using Microsoft.EntityFrameworkCore;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Data;

/// <summary>
/// C# のクラスと DB のテーブルをつなぐ「通訳」の役割をするクラス。
/// DbSet の1つ1つが、DB のテーブル1つに対応する。
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Part> Parts { get; set; }
    public DbSet<Cpu> Cpus { get; set; }
    public DbSet<Gpu> Gpus { get; set; }
    public DbSet<Motherboard> Motherboards { get; set; }
    public DbSet<Memory> Memories { get; set; }
    public DbSet<PowerSupply> PowerSupplies { get; set; }
    public DbSet<PcCase> Cases { get; set; }
    public DbSet<PriceRecord> PriceRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 継承の保存方法を TPT(子クラスごとに別のテーブル)にする。
        // 共通の情報は Parts テーブル、種類ごとの情報は Cpus などの子テーブルに入る。
        modelBuilder.Entity<Part>().UseTptMappingStrategy();

        // テーブル名を設計書(8.2)どおりにする。
        modelBuilder.Entity<Part>().ToTable("Parts");
        modelBuilder.Entity<Cpu>().ToTable("Cpus");
        modelBuilder.Entity<Gpu>().ToTable("Gpus");
        modelBuilder.Entity<Motherboard>().ToTable("Motherboards");
        modelBuilder.Entity<Memory>().ToTable("Memories");
        modelBuilder.Entity<PowerSupply>().ToTable("PowerSupplies");
        modelBuilder.Entity<PcCase>().ToTable("Cases");
        modelBuilder.Entity<PriceRecord>().ToTable("PriceRecords");
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // enum を DB に数字ではなく文字列("AM4" や "DDR5")で保存する。
        // DB を開いたときに読めるようにし、enum の並び順を変えてもデータがずれないようにするため。
        configurationBuilder.Properties<Socket>().HaveConversion<string>();
        configurationBuilder.Properties<MemoryType>().HaveConversion<string>();
    }
}
