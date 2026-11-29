using FFXIVClientStructs.FFXIV.Client.Game;
using Steward.Core;

namespace Steward.Services;

public sealed unsafe partial class MarketQueue
{
    private sealed record CrossSale(ulong Source,ulong Seller,Stock Stored,uint Estimate)
    {
        public Stock? Carried {get;set;}
    }
    private readonly List<CrossSale> crossSales=[];
    private CrossSale? crossRetrieval;
    private ulong crossCharacter;
    private uint crossWorld;
    private long crossDeadline;

    public bool CrossSaleRetainer(ulong id)=>id!=0&&view.Retainers.Contains(id)&&
        !config.ExcludedSaleRetainers.Contains(id)&&!config.Silver.Owns(id)&&config.SalesEnabledFor(id);
    public int? CrossMarketOccupancy(ulong retainer)=>MarketSnapshot(out var selected,out var listings)&&selected==retainer?listings.Count:null;

    private bool CrossSaleActive=>config.CrossRetainerSales&&config.EffectiveFeatures.NewListings&&config.ExecutionEnabled&&
        crossCharacter!=0&&crossCharacter==view.Character&&crossWorld==view.World&&Environment.TickCount64<crossDeadline&&
        !AutoDutyCoordination.OwnsTravel(pi);

    private bool CrossSaleEligible(Stock stock,ulong source,ulong seller)=>
        source!=seller&&CrossSaleRetainer(source)&&CrossSaleRetainer(seller)&&config.CrossSaleSources.Contains(source)&&!config.CrossSaleSources.Contains(seller)&&
        stock.Quantity==1&&view.Facts(stock.ItemId) is {Equipment:true,Marketable:true}&&
        marketJudge(stock,source,false) is {Outcome:Outcome.Market,MaximumRemovable:>=1}&&
        marketJudge(stock,seller,false) is {Outcome:Outcome.Market,MaximumRemovable:>=1};

    public ulong[] PlanCrossSales(ulong[] marketCounts,Func<ulong,IReadOnlyList<Stock>?> observedBags,bool preview)
    {
        EndCrossSales();
        if(view.World==0||view.Character==0||marketCounts.Length%2!=0||marketCounts.Length>20||
            !marketPreferencesReady()||!InventoryView.PlayerLoaded())return [];
        var counts=new Dictionary<ulong,int>();
        for(var i=0;i<marketCounts.Length;i+=2)
        {
            if(marketCounts[i+1]>20||!counts.TryAdd(marketCounts[i],(int)marketCounts[i+1]))return [];
        }
        var sources=counts.Where(p=>CrossSaleRetainer(p.Key)&&config.CrossSaleSources.Contains(p.Key))
            .SelectMany(p=>(observedBags(p.Key)??[]).Select(stock=>(Owner:p.Key,Stock:stock))).ToArray();
        var carried=view.Items.Select(s=>s.ItemId).ToHashSet();
        var free=Math.Max(0,InventoryView.FreeBagSlots()-1);
        var now=DateTimeOffset.UtcNow;
        List<CrossSale> plan=[];
        foreach(var (seller,listed) in counts.Where(p=>p.Value<20&&CrossSaleRetainer(p.Key)&&!config.CrossSaleSources.Contains(p.Key)).OrderBy(p=>p.Value))
        {
            var candidates=new List<(CrossSale Sale,int Priority,double Turnover)>();
            foreach(var (source,stock) in sources)
            {
                if(carried.Contains(stock.ItemId)||!CrossSaleEligible(stock,source,seller))continue;
                var item=view.Facts(stock.ItemId)!;
                var decision=marketJudge(stock,seller,false);
                var input=new ListingInput(item,stock,decision,MarketRule(item,stock,seller),PreviewReference(stock.ItemId,stock.Hq));
                var choice=ListingPlanner.Next(input,config.Pricing,view.World,config.Rules.MaximumPriceAgeMinutes,now);
                if(!choice.Eligible)continue;
                var statistics=SaleStatistics.Select(view.Evidence,item.Id,stock.Hq,config.Rules.Quality,view.World,now);
                var turnover=SaleTurnover.Days(1,statistics,now,config.Rules.SummaryRefreshHours);
                candidates.Add((new(source,seller,stock,choice.UnitPrice),ListingPlanner.Priority(input,choice),turnover));
            }
            var added=0;
            foreach(var candidate in candidates.OrderBy(p=>p.Priority).ThenBy(p=>p.Turnover).ThenByDescending(p=>p.Sale.Estimate))
            {
                if(plan.Count>=free||added>=20-listed)break;
                if(!carried.Add(candidate.Sale.Stored.ItemId))continue;
                plan.Add(candidate.Sale);
                added++;
            }
        }
        foreach(var sale in plan)
            history($"{(preview?"Would withdraw and list":"Cross-retainer sale planned")}: {view.Facts(sale.Stored.ItemId)?.Name} ({sale.Stored.ItemId}) x1 from {view.RetainerNames.GetValueOrDefault(sale.Source)} on {view.RetainerNames.GetValueOrDefault(sale.Seller)} at an estimated {sale.Estimate:N0} gil; cached planning, verify price live.");
        if(plan.Count==0)history("Cross-retainer sales: no eligible gear with a usable price, spare market capacity and room in the player bags.");
        if(preview||plan.Count==0)return [];
        crossSales.AddRange(plan);
        crossCharacter=view.Character;
        crossWorld=view.World;
        crossDeadline=Environment.TickCount64+15*60*1000;
        return plan.Select(p=>p.Source).Distinct().Concat(new[]{0UL}).Concat(plan.Select(p=>p.Seller).Distinct()).ToArray();
    }

    public bool HasCrossSaleVisit(ulong retainer,bool source)=>CrossSaleActive&&CrossSaleRetainer(retainer)&&
        crossSales.Any(p=>source?p.Source==retainer&&p.Carried==null:p.Seller==retainer&&p.Carried!=null);

    public bool IsCrossSaleRetrieval=>crossRetrieval!=null;
    public bool CanRetrieveCrossSale(Stock stock,ulong retainer)=>crossRetrieval is {} sale&&CrossSaleActive&&
        sale.Source==retainer&&sale.Stored==stock&&CrossSaleEligible(stock,retainer,sale.Seller)&&InventoryView.CanListStock(stock);

    public void WithdrawCrossSales(ulong source)
    {
        Queue.Begin();
        if(!HasCrossSaleVisit(source,true))return;
        foreach(var sale in crossSales.Where(s=>s.Source==source))
        {
            var attempted=false;
            Queue.Add(new("Withdraw gear for cross-retainer sale "+sale.Stored.ItemId,()=>
            {
                var manager=RetainerManager.Instance();
                if(!CrossSaleActive||manager==null||manager->LastSelectedRetainerId!=source||
                    !InventoryView.PlayerLoaded()||!InventoryView.Loaded(sale.Stored.Container))return StepResult.Failed;
                if(!pi.GetIpcSubscriber<ulong,bool>("AutoRetainer.InventoryPolicy.OwnsHandoff").InvokeFunc(view.Character))return StepResult.Failed;
                if(!attempted)
                {
                    refreshProtection();
                    if(!CrossSaleActive||!CrossSaleEligible(sale.Stored,source,sale.Seller)||!InventoryView.CanListStock(sale.Stored)||
                        InventoryView.FreeBagSlots()<2||view.Items.Any(s=>s.ItemId==sale.Stored.ItemId))return StepResult.Failed;
                    var payload=System.Text.Json.JsonSerializer.Serialize(new{sale.Stored.Container,sale.Stored.Slot,sale.Stored.ItemId,sale.Stored.Quantity,sale.Stored.Hq,Retainer=source});
                    crossRetrieval=sale;
                    attempted=true;
                    try
                    {
                        if(!pi.GetIpcSubscriber<ulong,string,bool>("AutoRetainer.InventoryPolicy.Retrieve").InvokeFunc(view.Character,payload))
                        {attempted=false;return StepResult.Failed;}
                    }
                    finally{crossRetrieval=null;}
                    return StepResult.Waiting;
                }
                if(InventoryView.ReadSlot(sale.Stored.Container,sale.Stored.Slot)==sale.Stored)return StepResult.Waiting;
                if(!StockTransition.Removed(sale.Stored,InventoryView.ReadSlot(sale.Stored.Container,sale.Stored.Slot),1,true))return StepResult.Failed;
                List<Stock> bags=[];
                foreach(var type in new[]{InventoryType.Inventory1,InventoryType.Inventory2,InventoryType.Inventory3,InventoryType.Inventory4})
                    InventoryView.Read(type,bags);
                var arrivals=bags.Where(s=>s.ItemId==sale.Stored.ItemId).ToArray();
                if(arrivals.Length==0)return StepResult.Waiting;
                if(arrivals.Length!=1||arrivals[0].Hq!=sale.Stored.Hq||arrivals[0].Quantity!=1)return StepResult.Failed;
                sale.Carried=arrivals[0];
                history($"Confirmed cross-retainer withdrawal of {sale.Stored.ItemId} x1 from {view.RetainerNames.GetValueOrDefault(source)} for {view.RetainerNames.GetValueOrDefault(sale.Seller)}.");
                return StepResult.Completed;
            },TimeoutMs:10000,CanSkip:()=>!attempted));
        }
    }

    public void ListCrossSales(ulong seller)
    {
        Queue.Begin();
        if(!HasCrossSaleVisit(seller,false)||!marketPreferencesReady())return;
        passComparisons.Clear();
        foreach(var sale in crossSales.Where(p=>p.Seller==seller&&p.Carried!=null))
        {
            Queue.Add(new("Verify cross-retainer listing "+sale.Stored.ItemId,()=>
            {
                if(!CrossSaleActive||sale.Carried is not {} carried||!MarketSnapshot(out var selected,out var listings)||selected!=seller||
                    listings.Count>=20||!InventoryView.CanListStock(carried))return StepResult.Completed;
                refreshProtection();
                if(!CrossSaleEligible(carried,sale.Source,seller))return StepResult.Completed;
                Enqueue(carried,seller,false,true,(_,success)=>{if(success)sale.Carried=null;},crossSaleGuard:()=>CrossSaleActive&&CrossSaleEligible(carried,sale.Source,seller));
                return StepResult.Completed;
            },CanSkip:()=>true));
        }
    }

    public void EndCrossSales()
    {
        var remaining=crossSales.Where(p=>p.Carried!=null).Select(p=>view.Facts(p.Stored.ItemId)?.Name??p.Stored.ItemId.ToString()).ToArray();
        crossSales.Clear();crossCharacter=0;crossWorld=0;crossRetrieval=null;
        if(remaining.Length>0)notify("Cross-retainer sales left gear in your bags: "+string.Join(", ",remaining)+".");
    }
}
