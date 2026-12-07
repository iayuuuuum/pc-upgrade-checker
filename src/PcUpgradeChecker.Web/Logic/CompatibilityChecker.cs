using System.Globalization;
using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// パーツ同士が組み合わせられるかを判定する(設計.md 5.3)。
/// DB や画面には触らず、渡されたパーツの数値だけで判定するので、単体テストで確認できる。
/// </summary>
public class CompatibilityChecker
{
    private readonly CompatibilitySettings _settings;

    public CompatibilityChecker(CompatibilitySettings settings)
    {
        _settings = settings;
    }

    // ---- 1つずつのチェック(段階7の連鎖コストでも、パーツを1つずつ試すのに使う) ----

    /// <summary>① CPU のソケットとマザボのソケットが同じか。</summary>
    public bool IsSocketCompatible(Cpu cpu, Motherboard motherboard)
    {
        return cpu.Socket == motherboard.Socket;
    }

    /// <summary>② マザボが対応するメモリ規格と、メモリの規格が同じか。</summary>
    public bool IsMemoryCompatible(Motherboard motherboard, Memory memory)
    {
        return motherboard.MemoryType == memory.MemoryType;
    }

    /// <summary>③ グラボの長さが、ケースに入る最大長以下か(ちょうど同じなら入る)。</summary>
    public bool FitsInCase(Gpu gpu, PcCase pcCase)
    {
        return gpu.LengthMm <= pcCase.MaxGpuLengthMm;
    }

    /// <summary>
    /// 必要な電源容量(W)を計算する。
    /// (CPU の最大消費電力 + グラボの消費電力 + その他)× 余裕の倍率 を、小数点以下を切り上げて返す。
    /// 例:Ryzen 7 5700X(88W)+ RTX 5070(250W)なら (88 + 250 + 100) × 1.3 = 569.4 → 570W
    /// 切り上げるのは、「足りないのに足りる」と出さないため。
    /// </summary>
    public int GetRequiredPowerSupplyW(Cpu cpu, Gpu gpu)
    {
        int totalPowerW = cpu.MaxPowerW + gpu.PowerW + _settings.OtherPowerW;
        decimal requiredW = totalPowerW * _settings.PowerSafetyFactor;
        return (int)Math.Ceiling(requiredW);
    }

    /// <summary>
    /// 必要な電源容量の計算式を、根拠として画面に出せる文章にする。
    /// 例:「(88 + 250 + その他 100) × 1.3 = 569.4 → 570W」
    /// </summary>
    public string ExplainRequiredPowerSupplyW(Cpu cpu, Gpu gpu)
    {
        int totalPowerW = cpu.MaxPowerW + gpu.PowerW + _settings.OtherPowerW;
        decimal exactW = totalPowerW * _settings.PowerSafetyFactor;
        int requiredW = GetRequiredPowerSupplyW(cpu, gpu);

        // 小数は国・地域の設定によって「1,3」のように表示が変わるので、InvariantCulture(地域に左右されない書式)で「1.3」にそろえる
        string factorText = _settings.PowerSafetyFactor.ToString(CultureInfo.InvariantCulture);
        string exactText = exactW.ToString("0.##", CultureInfo.InvariantCulture);

        // 割り切れたときは「= 650 → 650W」とせず「= 650W」にする
        string calculation = $"({cpu.MaxPowerW} + {gpu.PowerW} + その他 {_settings.OtherPowerW}) × {factorText}";
        return exactW == requiredW
            ? $"{calculation} = {requiredW}W"
            : $"{calculation} = {exactText} → {requiredW}W";
    }

    /// <summary>④ 電源の容量が、必要な電源容量以上か(ちょうど同じなら足りる)。</summary>
    public bool IsPowerSupplySufficient(Cpu cpu, Gpu gpu, PowerSupply powerSupply)
    {
        return powerSupply.CapacityW >= GetRequiredPowerSupplyW(cpu, gpu);
    }

    // ---- 構成全体のチェック ----

    /// <summary>
    /// 構成全体をチェックし、交換が必要なパーツの種類を設計どおりの順番(①〜④)で返す。
    /// CPU・グラボは「替えたいパーツ」なので、ここでは交換の対象にならない。
    /// </summary>
    public CompatibilityResult Check(PcBuild build)
    {
        var result = new CompatibilityResult();

        // ① ソケット
        if (!IsSocketCompatible(build.Cpu, build.Motherboard))
        {
            result.PartsToReplace.Add(PartType.Motherboard);
        }

        // ② メモリ規格
        if (!IsMemoryCompatible(build.Motherboard, build.Memory))
        {
            result.PartsToReplace.Add(PartType.Memory);
        }

        // ③ ケース。「分からない」(null)のときは、推測で判定せず「要確認」にする。
        if (build.Case == null)
        {
            result.CaseNeedsCheck = true;
        }
        else if (!FitsInCase(build.Gpu, build.Case))
        {
            result.PartsToReplace.Add(PartType.Case);
        }

        // ④ 電源。CPU とグラボが決まってから見るので最後。
        result.RequiredPowerSupplyW = GetRequiredPowerSupplyW(build.Cpu, build.Gpu);
        if (build.PowerSupply.CapacityW < result.RequiredPowerSupplyW)
        {
            result.PartsToReplace.Add(PartType.PowerSupply);
        }

        return result;
    }
}

/// <summary>構成全体をチェックした結果。</summary>
public class CompatibilityResult
{
    /// <summary>交換が必要なパーツの種類(チェックした順)。空なら、そのまま組み合わせられる。</summary>
    public List<PartType> PartsToReplace { get; } = new();

    /// <summary>ケースが「分からない」ため、グラボが入るか判定できなかったとき true。</summary>
    public bool CaseNeedsCheck { get; set; }

    /// <summary>必要な電源容量(W)。判定の根拠として画面に出すために持っておく。</summary>
    public int RequiredPowerSupplyW { get; set; }
}
