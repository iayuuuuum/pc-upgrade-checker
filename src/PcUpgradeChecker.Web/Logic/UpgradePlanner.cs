using PcUpgradeChecker.Web.Models;

namespace PcUpgradeChecker.Web.Logic;

/// <summary>
/// 候補ごとに、連鎖で必要になるパーツを選び、総額と警告をまとめる(設計.md 5.2・5.4・5.5)。
/// 互換性の判定そのものは CompatibilityChecker に任せ、このクラスは「何を買うか」を決める。
/// DB や画面には触らないので、単体テストで確認できる。
/// </summary>
public class UpgradePlanner
{
    /// <summary>これより少ないメモリ容量(GB)なら、容量不足の警告を出す。</summary>
    public const int LowMemoryWarningGb = 16;

    private readonly CompatibilityChecker _checker;

    public UpgradePlanner(CompatibilityChecker checker)
    {
        _checker = checker;
    }

    // ---- 候補の絞り込み(設計.md 5.2) ----

    /// <summary>
    /// CPU の候補:今の CPU より性能スコアが高く、価格の記録があるもの。
    /// 価格の記録がない「入力専用」の製品(生産終了品など)は、買えないので候補に出さない。
    /// </summary>
    public List<Cpu> FindCpuCandidates(Cpu currentCpu, IEnumerable<Cpu> allCpus)
    {
        return allCpus
            .Where(cpu => cpu.PerformanceScore > currentCpu.PerformanceScore)
            .Where(cpu => PriceLookup.HasPrice(cpu))
            .ToList();
    }

    /// <summary>グラボの候補:今のグラボより性能スコアが高く、価格の記録があるもの。</summary>
    public List<Gpu> FindGpuCandidates(Gpu currentGpu, IEnumerable<Gpu> allGpus)
    {
        return allGpus
            .Where(gpu => gpu.PerformanceScore > currentGpu.PerformanceScore)
            .Where(gpu => PriceLookup.HasPrice(gpu))
            .ToList();
    }

    // ---- 交換プランを作る ----

    /// <summary>CPU を newCpu に替えるときの交換プランを作る。</summary>
    public UpgradePlan CreateCpuPlan(PcBuild currentBuild, Cpu newCpu, PartCatalog catalog)
    {
        var plan = new UpgradePlan();
        AddItem(plan, PartType.Cpu, newCpu);

        // 今の構成をコピーし、CPU だけ差し替えた構成から連鎖を調べる(渡された構成は書き換えない)
        var newBuild = CopyBuild(currentBuild);
        newBuild.Cpu = newCpu;
        AddChainParts(plan, newBuild, catalog);

        // マザボを交換するか(未登録で買えない場合も「交換が必要」なのは同じ)
        bool replacesMotherboard = NeedsReplacement(plan, PartType.Motherboard);
        if (replacesMotherboard)
        {
            plan.Warnings.Add("マザボを交換します。CPUクーラーが新しいソケットに取り付けられるか、"
                + "ケースにマザボの大きさ(ATX・MicroATX など)が合うかを確認してください(要確認)。");
        }
        else
        {
            plan.Warnings.Add("今のマザボをそのまま使います。CPU によってはマザボの BIOS 更新が必要な場合があります(要確認)。");
        }

        AddMemoryWarning(plan, newBuild);
        return plan;
    }

    /// <summary>グラボを newGpu に替えるときの交換プランを作る。</summary>
    public UpgradePlan CreateGpuPlan(PcBuild currentBuild, Gpu newGpu, PartCatalog catalog)
    {
        var plan = new UpgradePlan();
        AddItem(plan, PartType.Gpu, newGpu);

        var newBuild = CopyBuild(currentBuild);
        newBuild.Gpu = newGpu;
        AddChainParts(plan, newBuild, catalog);

        // ケースが「分からない」ときは、推測で「入る」と出さず要確認にする
        if (newBuild.Case == null)
        {
            plan.Warnings.Add("ケースに入るグラボの長さが分からないため、グラボがケースに入るか確認してください(要確認)。");
        }

        // 長さは売れ筋の中で長めの値で判定しているが、モデルによって違うので念のため確認してもらう
        plan.Warnings.Add("グラボの長さは同じ GPU でもモデルによって違います。買うモデルの長さを確認してください(要確認)。");

        AddMemoryWarning(plan, newBuild);
        return plan;
    }

    // ---- 連鎖で買うパーツを選ぶ(設計.md 5.3 の順番 ①〜④) ----

    /// <summary>
    /// 新しい構成を ①ソケット ②メモリ規格 ③ケース ④電源 の順に調べ、必要なパーツを plan に追加する。
    /// 選んだパーツは newBuild にも入れて、次のチェックはそのパーツで行う。
    /// チェックごとの結果と根拠も plan.Checks に記録する(③候補の詳細で表示するため)。
    /// </summary>
    private void AddChainParts(UpgradePlan plan, PcBuild newBuild, PartCatalog catalog)
    {
        // ① ソケットが合わなければマザボを選ぶ
        string socketBasis = $"CPU {newBuild.Cpu.Name}:{newBuild.Cpu.Socket} / マザボ {newBuild.Motherboard.Name}:{newBuild.Motherboard.Socket}";
        if (_checker.IsSocketCompatible(newBuild.Cpu, newBuild.Motherboard))
        {
            AddCheck(plan, "① ソケット", CheckOutcome.Compatible, socketBasis);
        }
        else
        {
            var motherboard = ChooseMotherboard(newBuild.Cpu, newBuild.Memory, catalog);
            if (motherboard == null)
            {
                // マザボが決まらないと、メモリが合うかも分からないので、マザボを未登録としてここで止める。
                // ケースと電源はマザボと関係ないので、このあと続けて調べる。
                plan.MissingPartTypes.Add(PartType.Motherboard);
                AddCheck(plan, "① ソケット", CheckOutcome.NotRegistered, $"{socketBasis} → 合うマザボが未登録");
            }
            else
            {
                AddItem(plan, PartType.Motherboard, motherboard);
                newBuild.Motherboard = motherboard;
                AddCheck(plan, "① ソケット", CheckOutcome.Replaced, $"{socketBasis} → {motherboard.Name} に交換");
            }
        }

        // ② メモリ規格が合わなければメモリを選ぶ(マザボが未登録のときは調べない)
        if (plan.MissingPartTypes.Contains(PartType.Motherboard))
        {
            AddCheck(plan, "② メモリ規格", CheckOutcome.NotChecked, "マザボが決まらないため判定できません");
        }
        else
        {
            string memoryBasis = $"マザボ {newBuild.Motherboard.Name}:{newBuild.Motherboard.MemoryType} / メモリ {newBuild.Memory.Name}:{newBuild.Memory.MemoryType}";
            if (_checker.IsMemoryCompatible(newBuild.Motherboard, newBuild.Memory))
            {
                AddCheck(plan, "② メモリ規格", CheckOutcome.Compatible, memoryBasis);
            }
            else
            {
                var memory = ChooseMemory(newBuild.Motherboard.MemoryType, newBuild.Memory.CapacityGb, catalog);
                if (memory == null)
                {
                    plan.MissingPartTypes.Add(PartType.Memory);
                    AddCheck(plan, "② メモリ規格", CheckOutcome.NotRegistered, $"{memoryBasis} → 合うメモリ({newBuild.Memory.CapacityGb}GB 以上)が未登録");
                }
                else
                {
                    AddItem(plan, PartType.Memory, memory);
                    AddCheck(plan, "② メモリ規格", CheckOutcome.Replaced, $"{memoryBasis} → {memory.Name} に交換(今の容量 {newBuild.Memory.CapacityGb}GB 以上で一番安いもの)");
                    newBuild.Memory = memory;
                }
            }
        }

        // ③ グラボがケースに入らなければケースを選ぶ(ケースが「分からない」ときは判定しない)
        if (newBuild.Case == null)
        {
            AddCheck(plan, "③ ケース", CheckOutcome.NeedsCheck, $"グラボ {newBuild.Gpu.Name}:{newBuild.Gpu.LengthMm}mm / ケースの対応長が分からない");
        }
        else
        {
            var gpu = newBuild.Gpu;
            string caseBasis = $"グラボ {gpu.Name}:{gpu.LengthMm}mm / ケース {newBuild.Case.Name}:最大 {newBuild.Case.MaxGpuLengthMm}mm";
            if (_checker.FitsInCase(gpu, newBuild.Case))
            {
                AddCheck(plan, "③ ケース", CheckOutcome.Compatible, caseBasis);
            }
            else
            {
                var pcCase = Cheapest(catalog.Cases.Where(c => _checker.FitsInCase(gpu, c)));
                if (pcCase == null)
                {
                    plan.MissingPartTypes.Add(PartType.Case);
                    AddCheck(plan, "③ ケース", CheckOutcome.NotRegistered, $"{caseBasis} → 入るケースが未登録");
                }
                else
                {
                    AddItem(plan, PartType.Case, pcCase);
                    newBuild.Case = pcCase;
                    AddCheck(plan, "③ ケース", CheckOutcome.Replaced, $"{caseBasis} → {pcCase.Name} に交換");
                }
            }
        }

        // ④ 電源が足りなければ、必要な容量以上で一番安い電源を選ぶ
        plan.RequiredPowerSupplyW = _checker.GetRequiredPowerSupplyW(newBuild.Cpu, newBuild.Gpu);
        string powerBasis = $"{_checker.ExplainRequiredPowerSupplyW(newBuild.Cpu, newBuild.Gpu)} 必要 / 電源 {newBuild.PowerSupply.CapacityW}W";
        if (newBuild.PowerSupply.CapacityW >= plan.RequiredPowerSupplyW)
        {
            AddCheck(plan, "④ 電源", CheckOutcome.Compatible, powerBasis);
        }
        else
        {
            int requiredW = plan.RequiredPowerSupplyW;
            var powerSupply = Cheapest(catalog.PowerSupplies.Where(p => p.CapacityW >= requiredW));
            if (powerSupply == null)
            {
                plan.MissingPartTypes.Add(PartType.PowerSupply);
                AddCheck(plan, "④ 電源", CheckOutcome.NotRegistered, $"{powerBasis} → 足りる電源が未登録");
            }
            else
            {
                AddItem(plan, PartType.PowerSupply, powerSupply);
                newBuild.PowerSupply = powerSupply;
                AddCheck(plan, "④ 電源", CheckOutcome.Replaced, $"{powerBasis} → {powerSupply.Name} に交換");
            }
        }
    }

    /// <summary>チェック1つ分の結果を plan に記録する。</summary>
    private static void AddCheck(UpgradePlan plan, string name, CheckOutcome outcome, string basis)
    {
        plan.Checks.Add(new CompatibilityCheckRecord { Name = name, Outcome = outcome, Basis = basis });
    }

    /// <summary>
    /// ソケットが合うマザボを1つずつ試し、「マザボ+必要ならメモリ」の合計が一番安いものを選ぶ(設計.md 5.4)。
    /// マザボ単体で一番安いものを選ばないのは、DDR4 用のマザボなら今のメモリを使い回せて、
    /// 連鎖全体では安くなる場合があるため。
    /// 合うメモリが未登録の組み合わせより、メモリまでそろう組み合わせを優先する。
    /// 合うマザボが1つもなければ null。
    /// </summary>
    private Motherboard? ChooseMotherboard(Cpu cpu, Memory currentMemory, PartCatalog catalog)
    {
        Motherboard? bestMotherboard = null;
        int bestTotalYen = 0;
        bool bestIsComplete = false;

        foreach (var motherboard in catalog.Motherboards)
        {
            if (!_checker.IsSocketCompatible(cpu, motherboard) || !PriceLookup.HasPrice(motherboard))
            {
                continue;
            }

            int totalYen = GetPriceYen(motherboard);
            bool isComplete = true;

            // このマザボで今のメモリが使えなければ、新しいメモリの価格も足す
            if (!_checker.IsMemoryCompatible(motherboard, currentMemory))
            {
                var memory = ChooseMemory(motherboard.MemoryType, currentMemory.CapacityGb, catalog);
                if (memory == null)
                {
                    isComplete = false;
                }
                else
                {
                    totalYen += GetPriceYen(memory);
                }
            }

            // 1つ目、メモリまでそろう組み合わせが初めて見つかった、または同じ条件でより安い → 入れ替える
            bool isBetter = bestMotherboard == null
                || (isComplete && !bestIsComplete)
                || (isComplete == bestIsComplete && totalYen < bestTotalYen);
            if (isBetter)
            {
                bestMotherboard = motherboard;
                bestTotalYen = totalYen;
                bestIsComplete = isComplete;
            }
        }

        return bestMotherboard;
    }

    /// <summary>指定の規格で、指定の容量以上のうち一番安いメモリ。なければ null。</summary>
    private static Memory? ChooseMemory(MemoryType memoryType, int minCapacityGb, PartCatalog catalog)
    {
        return Cheapest(catalog.Memories.Where(m => m.MemoryType == memoryType && m.CapacityGb >= minCapacityGb));
    }

    // ---- 小さな道具 ----

    /// <summary>価格の記録があるもののうち、今の価格が一番安いもの。なければ null。</summary>
    private static T? Cheapest<T>(IEnumerable<T> parts) where T : Part
    {
        return parts
            .Where(part => PriceLookup.HasPrice(part))
            .OrderBy(part => GetPriceYen(part))
            .FirstOrDefault();
    }

    /// <summary>今の価格(円)。価格の記録があるパーツにだけ使う。</summary>
    private static int GetPriceYen(Part part)
    {
        return PriceLookup.GetLatest(part)!.PriceYen;
    }

    /// <summary>買うパーツを plan に追加する。</summary>
    private static void AddItem(UpgradePlan plan, PartType partType, Part part)
    {
        var latest = PriceLookup.GetLatest(part)
            ?? throw new ArgumentException($"{part.Name} には価格の記録がないため、交換プランに入れられません。");

        plan.Items.Add(new PlanItem
        {
            PartType = partType,
            Part = part,
            PriceYen = latest.PriceYen,
            PriceRecordedOn = latest.RecordedOn,
        });
    }

    /// <summary>その種類を交換する必要があるか(買う、または未登録で買えない)。</summary>
    private static bool NeedsReplacement(UpgradePlan plan, PartType partType)
    {
        return plan.Items.Any(item => item.PartType == partType)
            || plan.MissingPartTypes.Contains(partType);
    }

    /// <summary>交換後のメモリが少なければ警告する。</summary>
    private static void AddMemoryWarning(UpgradePlan plan, PcBuild newBuild)
    {
        if (newBuild.Memory.CapacityGb < LowMemoryWarningGb)
        {
            plan.Warnings.Add($"メモリが {newBuild.Memory.CapacityGb}GB です。{LowMemoryWarningGb}GB 未満だと、"
                + "ゲームによっては容量が足りないことがあります。");
        }
    }

    /// <summary>構成をコピーする(パーツ自体は同じものを指す)。</summary>
    private static PcBuild CopyBuild(PcBuild build)
    {
        return new PcBuild
        {
            Cpu = build.Cpu,
            Motherboard = build.Motherboard,
            Memory = build.Memory,
            Gpu = build.Gpu,
            PowerSupply = build.PowerSupply,
            Case = build.Case,
        };
    }
}
