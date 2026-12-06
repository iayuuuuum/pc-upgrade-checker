namespace PcUpgradeChecker.Web.Models;

/// <summary>メモリ(規格の代表で登録。例:DDR5 32GB)。DB では Memories テーブルになる。</summary>
public class Memory : Part
{
    public MemoryType MemoryType { get; set; }

    /// <summary>容量(GB)。</summary>
    public int CapacityGb { get; set; }
}
