namespace Steward.Core;

public enum Outcome { Ignore, Keep, CollectArmoire, CollectDresser, Market, Dispose, Wait, StoreRetainer }
public enum QualityMode { Separate, Combined }
public enum ItemGroup { Any, Gear, Other }
public enum SourceKind { Unknown, Ordinary, Special, NormalDungeon, NormalRaid, AllianceRaid, SavageRaid, HighEnd }
public sealed record ItemFacts(uint Id, string Name, bool Equipment, byte Rarity, int EquipLevel,
    bool Marketable, bool ArmoireEligible, SourceKind Source, uint Category, uint NpcPrice = 0, bool DesignedForGlamour = false, bool HasItemAction = false, bool IsTopRankMateria = false, bool RepeatableStarter = false)
{
    public string? RelicFamily { get; init; }
    public DutyCurrencyKind DutyCurrency { get; init; }
    public uint DisposalCategory => DutyCurrency==DutyCurrencyKind.Legacy ? Steward.Core.DutyCurrency.LegacyCategory :
        Category==SaleRule.Materia ? SaleCategory : Category;
    public uint SaleCategory => Category switch
    {
        SaleRule.OrchestrionRoll => HasItemAction ? SaleRule.FinishedRoll : SaleRule.RollMaterial,
        SaleRule.Materia => IsTopRankMateria ? SaleRule.TopMateria : SaleRule.OtherMateria,
        _ => Category
    };
}
public sealed record Stock(uint ItemId, bool Hq, uint Quantity, uint Container, ushort Slot)
{
    // Missing on old caches and synthetic review stocks. Only an observed true bypasses market valuation.
    public bool? Spiritbound { get; init; }
}
public sealed record Quote(uint ItemId, bool Hq, uint World, uint UnitPrice, DateTimeOffset Observed,
    string Source, bool Own = false);
public sealed record Decision(Outcome Outcome, string Reason, SaleRule? Rule = null, uint? UnitPrice = null, bool SaleRejected = false, uint? MaximumRemovable = null, bool PriceEvidenceMissing = false);
public sealed class SaleRule
{
    public const uint OrchestrionRoll = 94;
    // Sale-only identifiers outside the range of native ItemUICategory rows.
    public const uint FinishedRoll = 1000094;
    public const uint RollMaterial = 2000094;
    public const uint Materia = 58;
    public const uint TopMateria = 1000058;
    public const uint OtherMateria = 2000058;
    public static void ExpandSaleCategories(HashSet<uint> categories)
    {
        if(categories.Remove(Materia)) categories.UnionWith([TopMateria, OtherMateria]);
        if(categories.Remove(OrchestrionRoll)) categories.UnionWith([FinishedRoll, RollMaterial]);
    }
    public string Name { get; set; } = "Sale rule";
    public bool Enabled { get; set; } = true;
    public HashSet<uint> ItemIds { get; set; } = [];
    public uint Category { get; set; }
    public ItemGroup Group { get; set; }
    public HashSet<uint> Categories { get; set; } = [];
    public HashSet<uint> ExcludedCategories { get; set; } = [];
    public bool UseRetainerFilter { get; set; }
    public HashSet<ulong> ExcludedRetainers { get; set; } = [];
    public bool? Hq { get; set; }
    public uint MinimumUnit { get; set; } = 1000;
    public uint MinimumTotal { get; set; } = 5000;
    public bool AllowLowPriority { get; set; }
    public uint LowPriorityMinimumUnit { get; set; } = 500;
    public uint LowPriorityMinimumTotal { get; set; } = 2500;
    [System.Text.Json.Serialization.JsonIgnore] public uint ListingMinimumUnit=>AllowLowPriority?Math.Max(1,Math.Min(MinimumUnit,LowPriorityMinimumUnit)):MinimumUnit;
    [System.Text.Json.Serialization.JsonIgnore] public uint ListingMinimumTotal=>AllowLowPriority?Math.Max(1,Math.Min(MinimumTotal,LowPriorityMinimumTotal)):MinimumTotal;
    public int Priority(double? unit,uint quantity)=>AllowLowPriority&&(!unit.HasValue||unit<MinimumUnit||unit*quantity<MinimumTotal)?1:0;
    public int MaximumStack { get; set; } = 99;
    public int? MaximumListingDays { get; set; }
    public double? MinimumDailySales { get; set; }
    public bool AllowOlderSaleValue { get; set; } = true;
    public bool Matches(ItemFacts item, Stock stock, ulong retainer=0) => Enabled &&
        (retainer==0 || !UseRetainerFilter || !ExcludedRetainers.Contains(retainer)) &&
        (ItemIds.Count == 0 || ItemIds.Contains(item.Id)) &&
        (Group==ItemGroup.Any || Group==ItemGroup.Gear&&item.Equipment || Group==ItemGroup.Other&&!item.Equipment) &&
        (Categories.Count==0 ? Category==0||Category==item.Category : (Categories.Contains(item.SaleCategory) || Categories.Contains(item.Category))) &&
        !ExcludedCategories.Contains(item.SaleCategory) && !ExcludedCategories.Contains(item.Category) &&
        (Hq == null || Hq == stock.Hq);
}
public sealed class RuleSettings
{
    public GlamourFilters Glamour { get; set; }=new();
    public HashSet<uint> Ignored { get; set; } = [];
    public HashSet<uint> IgnoredCategories { get; set; } = [];
    public bool IsIgnored(ItemFacts item)=>Ignored.Contains(item.Id)||IgnoredCategories.Contains(item.Category);
    public HashSet<uint> Keep { get; set; } = [];
    public HashSet<uint> CollectionKeep { get; set; } = [];
    public Dictionary<uint,uint> QuantityReserves { get; set; } = [];
    public HashSet<uint> NonEquipmentDisposal { get; set; } = [];
    public HashSet<uint> NonEquipmentDisposalCategories { get; set; } = [];
    public bool AllowsNonEquipmentDisposal(ItemFacts item)=>!item.Equipment&&item.DutyCurrency!=DutyCurrencyKind.Protected&&
        (item.DutyCurrency==DutyCurrencyKind.Legacy?NonEquipmentDisposalCategories.Contains(DutyCurrency.LegacyCategory):
        NonEquipmentDisposal.Contains(item.Id)||NonEquipmentDisposalCategories.Contains(item.DisposalCategory)||NonEquipmentDisposalCategories.Contains(item.Category));
    public HashSet<uint> CommonGlamour { get; set; } = [];
    public List<SaleRule> Sales { get; set; } = [];
    public int MaximumPriceAgeMinutes { get; set; } = 30; // Native/imported listing evidence only.
    public int AllaganCacheHours { get; set; } = 24; // Reprice screening only; never execution evidence.
    public int SummaryRefreshHours { get; set; } = 2;
    public int SummaryHistoryDays { get; set; } = 28;
    public QualityMode Quality { get; set; } = QualityMode.Separate;
    public bool PreferFasterSales { get; set; }
    public int DresserEmptySlots { get; set; } = 20;
}
public sealed class Evidence
{
    public IReadOnlyList<Quote> AllaganPrices { get; set; }=[];
    public void InvalidateLive()
    {
        DresserKnown=ArmoireKnown=GearsetsReady=ReferencesReady=false;
    }
    public Func<Stock,ulong,string?>? VerifiedRetainerCopy { get; set; }
    public bool ReferencesReady { get; set; }
    public HashSet<uint> RelistingHolds { get; set; }=[];
    public HashSet<uint> References { get; set; } = [];
    public HashSet<uint> CuratedGlamour { get; set; } = [];
    public HashSet<uint> Gearsets { get; set; } = [];
    public bool GearsetsReady { get; set; }
    public bool DresserKnown { get; set; }
    public DateTimeOffset? SessionDresserObservedAt { get; set; }
    public bool ArmoireKnown { get; set; }
    public bool CachedDresserKnown { get; set; }
    public bool CachedArmoireKnown { get; set; }
    public HashSet<uint> CachedDresser { get; set; } = [];
    public HashSet<uint> CachedArmoire { get; set; } = [];
    public HashSet<uint> Dresser { get; set; } = [];
    public Dictionary<uint,int> DresserCopyCounts { get; set; } = [];
    public HashSet<uint> GlamaholicReferences { get; set; } = [];
    public HashSet<uint>? AetherloomReferences { get; set; }
    public bool GlamaholicKnown { get; set; }
    public uint? OmittedDresserItem { get; set; }
    public HashSet<uint> Armoire { get; set; } = [];
    public HashSet<uint> PendingCollection { get; set; } = [];
    public int? DresserFreeSlots { get; set; }
    public List<Stock> ReserveStocks { get; set; } = [];
    public bool StatisticsRequired { get; set; }
    public Dictionary<(uint, bool), SaleStatistic> SaleStatistics { get; set; } = [];
    public Dictionary<(uint, bool), Quote> Prices { get; set; } = [];
    public Dictionary<(uint, bool), Quote> PublicOwnPrices { get; set; } = [];
}
public static class Rules
{
    public static Decision Judge(ItemFacts item, Stock stock, RuleSettings settings, Evidence evidence,
        uint world, DateTimeOffset now, ulong retainer=0)
    {
        if(item.Id==0 || stock.ItemId!=item.Id || stock.Quantity==0) return new(Outcome.Wait, "Invalid item or inventory evidence");
        if(settings.Ignored.Contains(item.Id)) return new(Outcome.Ignore, "Excluded from all Steward handling");
        if(settings.IgnoredCategories.Contains(item.Category)) return new(Outcome.Ignore, "Item category excluded from all Steward handling");
        if(settings.Keep.Contains(item.Id)) return new(Outcome.Keep, "Explicit keep override");
        if(!evidence.GearsetsReady || !evidence.ReferencesReady) return new(Outcome.Wait, "Glamour references or gear sets are unavailable");
        if(evidence.Gearsets.Contains(item.Id)) return new(Outcome.Keep, "Equipped or referenced by a gear set");
        if(item.Equipment&&item.RelicFamily is string relic) return new(Outcome.Keep, $"Protected relic equipment ({relic}): eligible for normal retainer storage");
        var nonEquipmentHold=NonEquipmentProtection.Reason(item);
        var removable=QuantityReserve.Removable(stock,settings.QuantityReserves.GetValueOrDefault(item.Id),evidence.ReserveStocks);
        if(removable==null)return new(Outcome.Wait,"Quantity reserve needs live source inventory");
        if(removable==0)return new(Outcome.Keep,"Quantity reserve protects this stack");
        if(settings.CollectionKeep.Contains(item.Id)&&!item.Equipment&&!item.ArmoireEligible)return new(Outcome.Keep,"Supplemental collection item has no equipment storage destination");
        var protections=GlamourProtection.Match(item,settings,evidence);
        var collect=protections!=GlamourMatch.None;
        // A retainer storage slot can never use itself (or a second retainer) as its reserve.
        // Existing listings may be assessed against a separate ordinary-inventory copy.
        var retainedBy=protections==GlamourMatch.Unknown && evidence.OmittedDresserItem==null &&
            (stock.Container<4 || stock.Container==12002 && retainer!=0)
            ? evidence.VerifiedRetainerCopy?.Invoke(stock,retainer) : null;
        if(collect && retainedBy==null)
        {
            // The cabinet can accept its missing copy even while the dresser is closed.
            if(item.ArmoireEligible && evidence.ArmoireKnown && !evidence.Armoire.Contains(item.Id))
                return new(Outcome.CollectArmoire, "Live armoire is missing this item");
            if(!evidence.DresserKnown || !evidence.ArmoireKnown)
                return evidence.CachedDresser.Contains(item.Id)||evidence.CachedArmoire.Contains(item.Id)
                    ?new(Outcome.Keep,"Cached collection copy is unverified; preserve until collection is observed")
                    :new(Outcome.Wait,"Live dresser or armoire ownership is unavailable");
            if(!evidence.Armoire.Contains(item.Id) && (item.ArmoireEligible || evidence.OmittedDresserItem==item.Id || !evidence.Dresser.Contains(item.Id)))
            {
                if(protections==GlamourMatch.Unknown)
                    return new(Outcome.Keep, "Acquisition source is uncertain; preserve for collection");
                if(!item.ArmoireEligible && evidence.DresserFreeSlots is int free && free<=Math.Clamp(settings.DresserEmptySlots,0,800))
                    return new(Outcome.StoreRetainer,"Protected overflow: store in a retainer until dresser space is available");
                return new(item.ArmoireEligible ? Outcome.CollectArmoire : Outcome.CollectDresser, "An exact copy is missing from the collection");
            }
        }
        if(nonEquipmentHold!=null)return new(Outcome.Keep,nonEquipmentHold);
        string SaleReason(string reason)=>retainedBy==null ? reason : $"{reason}; verified separate copy on {retainedBy}";
        var spiritbound=item.Equipment&&stock.Spiritbound==true;
        var rule = spiritbound?null:settings.Sales.FirstOrDefault(r => r.Matches(item, stock, retainer));
        var saleRejected=spiritbound;
        var noRecentSales=false;
        string? adjustedPrice=null;
        if(item.Marketable&&!spiritbound)
        {
            if(world==0)return new(Outcome.Wait,"Current world is unavailable; market valuation is blocked");
            noRecentSales=SaleStatistics.NoRecentSales(evidence,item.Id,stock.Hq,settings.Quality,world,now,settings.SummaryRefreshHours)!=null;
            if(noRecentSales)
                saleRejected=rule!=null;
            else if(evidence.StatisticsRequired||rule?.MinimumDailySales!=null)
            {
                var value=SaleStatistics.Select(evidence,item.Id,stock.Hq,settings.Quality,world,now);
                if(value==null)return new(Outcome.Wait,"Average sale value unavailable; sale and disposal held",rule,PriceEvidenceMissing:true);
                var current=value.RecentSales&&value.ValueObserved.HasValue&&now-value.ValueObserved.Value<=TimeSpan.FromHours(Math.Clamp(settings.SummaryRefreshHours,1,168));
                if(rule!=null)
                {
                    if(!current&&!rule.AllowOlderSaleValue)return new(Outcome.Wait,"Rule requires recent sale evidence",rule,PriceEvidenceMissing:true);
                    if(rule.MinimumDailySales is double minimum && (value.DailySales==null||!current))
                        return new(Outcome.Wait,"Rule sales velocity is unknown; item held",rule,PriceEvidenceMissing:true);
                    var quantity=Math.Min(removable.Value,(uint)Math.Clamp(rule.MaximumStack,1,9999));
                    if(value.Average>=rule.ListingMinimumUnit&&value.Average*quantity>=rule.ListingMinimumTotal&&
                        (rule.MinimumDailySales==null||value.DailySales>=rule.MinimumDailySales))
                        return new(Outcome.Market,SaleReason((rule.Priority(value.Average,quantity)>0?"Low-priority sale; fill spare slots: ":"Matches average-value and sales-velocity rule: ")+rule.Name),rule,(uint)Math.Floor(value.Average!.Value),MaximumRemovable:removable);
                    saleRejected=true;
                    if(current&&value.ReportedAverage is double reported&&value.Average is double typical&&
                        (typical<rule.ListingMinimumUnit||typical*quantity<rule.ListingMinimumTotal))
                        adjustedPrice=$"Typical sale price {typical:N0} gil failed the sale floor after high outliers inflated the reported average to {reported:N0} gil";
                }
                // An old value can propose a sale. Without explicit zero-sales evidence, incomplete or stale history holds disposal.
                if(!current)return new(Outcome.Wait,"Older sale value retained; disposal held without recent sales",rule,SaleRejected:saleRejected,PriceEvidenceMissing:true);
            }
            else
            {
            var candidates = evidence.Prices.Values.Where(p => p.ItemId == item.Id && p.World == world && !p.Own &&
                (settings.Quality == QualityMode.Combined || p.Hq == stock.Hq) && p.UnitPrice > 0 &&
                p.Observed <= now && now-p.Observed <= TimeSpan.FromMinutes(settings.MaximumPriceAgeMinutes));
            var quote = candidates.OrderBy(p => p.UnitPrice).FirstOrDefault();
            if(quote == null) return new(Outcome.Wait, "No fresh competing price; disposal is blocked",PriceEvidenceMissing:true);
            if(rule != null)
            {
                var quantity = Math.Min(removable.Value, (uint)Math.Clamp(rule.MaximumStack, 1, 9999));
                if(quote.UnitPrice >= rule.ListingMinimumUnit && (ulong)quote.UnitPrice*quantity >= rule.ListingMinimumTotal)
                    return new(Outcome.Market, SaleReason("Matches sale rule: " + rule.Name), rule, quote.UnitPrice,MaximumRemovable:removable);
            }
        }
        }
        if(!item.Equipment && !settings.AllowsNonEquipmentDisposal(item))
            return new(Outcome.Keep, "Non-equipment disposal requires explicit item permission",rule,SaleRejected:saleRejected);
        if(removable<stock.Quantity)return new(Outcome.Keep,"Stack contains a quantity reserve; whole-stack disposal blocked",rule);
        string DisposalReason(string reason)=>spiritbound?"This copy is spiritbound and cannot be sold on the Market Board; "+reason:
            noRecentSales ? "No sales recorded in the configured market history window; "+reason :
            adjustedPrice==null?reason:adjustedPrice+"; "+reason;
        if(retainedBy!=null)return new(Outcome.Dispose,DisposalReason($"Verified separate copy on {retainedBy}; surplus may use AutoRetainer disposal rules"),rule,SaleRejected:saleRejected);
        return new(Outcome.Dispose, DisposalReason(item.DutyCurrency==DutyCurrencyKind.Legacy?
            "Verified older normal-duty exchange token; all known duties allow unrestricted parties":
            collect ? "Exact copy already collected; surplus may use AutoRetainer disposal rules" : "Outside collection rules; use AutoRetainer disposal rules"),rule,SaleRejected:saleRejected);
    }
}
