namespace PcUpgradeChecker.Web.Models;

/// <summary>マザボ(規格の代表で登録。例:AM5・DDR5)。DB では Motherboards テーブルになる。</summary>
public class Motherboard : Part
{
    public Socket Socket { get; set; }

    /// <summary>対応しているメモリの規格。</summary>
    public MemoryType MemoryType { get; set; }
}
