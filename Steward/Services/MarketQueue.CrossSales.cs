using FFXIVClientStructs.FFXIV.Client.Game;
using Steward.Core;

namespace Steward.Services;

public sealed unsafe partial class MarketQueue
{
    private sealed record CrossSale(ulong Source,ulong Seller,Stock Stored,uint Estimate)
    {
        public Stock? Carried {get;set;}
        public string? HoldReason {get;set;}
    }
    private readonly List<CrossSale> crossSales=[];
    private (CrossSale Sale,Stock Source)? crossRetrieval;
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
    public bool CanRetrieveCrossSale(Stock stock,ulong retainer)=>crossRetrieval is {} withdrawal&&CrossSaleActive&&
        withdrawal.Sale.Source==retainer&&withdrawal.Source==stock&&CrossSaleEligible(stock,retainer,withdrawal.Sale.Seller)&&InventoryView.CanListStock(stock);

    private StepResult HoldCrossSale(CrossSale sale,string reason)
    {
        sale.HoldReason=reason;
        history($"Cross-retainer sale held: {sale.Stored.ItemId} from {view.RetainerNames.GetValueOrDefault(sale.Source)} for {view.RetainerNames.GetValueOrDefault(sale.Seller)}; {reason}");
        return StepResult.Completed;
    }

    public void WithdrawCrossSales(ulong source)
    {
        Queue.Begin();
        if(!HasCrossSaleVisit(source,true))return;
        foreach(var sale in crossSales.Where(s=>s.Source==source))
        {
            var attempted=false;
            Stock? submittedSource=null;
            Queue.Add(new("Withdraw gear for cross-retainer sale "+sale.Stored.ItemId,()=>
            {
                var manager=RetainerManager.Instance();
                if(!CrossSaleActive||manager==null||manager->LastSelectedRetainerId!=source||
                    !InventoryView.PlayerLoaded()||!InventoryView.Loaded(sale.Stored.Container))
                    return attempted?StepResult.Failed:HoldCrossSale(sale,"Source retainer, inventory or workflow is unavailable");
                if(!pi.GetIpcSubscriber<ulong,bool>("AutoRetainer.InventoryPolicy.OwnsHandoff").InvokeFunc(view.Character))
                    return attempted?StepResult.Failed:HoldCrossSale(sale,"AutoRetainer handoff unavailable");
                if(!attempted)
                {
                    refreshProtection();
                    if(InventoryView.ListingSourceBlock(sale.Stored) is {} block)return HoldCrossSale(sale,block);
                    var current=InventoryView.ReadSlot(sale.Stored.Container,sale.Stored.Slot);
                    if(current==null||current!=sale.Stored with{Spiritbound=current.Spiritbound})return HoldCrossSale(sale,"Source slot changed since planning");
                    if(!CrossSaleActive||!CrossSaleEligible(current,source,sale.Seller))return HoldCrossSale(sale,"Live sale or protection rules no longer permit the transfer");
                    if(InventoryView.FreeBagSlots()<2)return HoldCrossSale(sale,"Player bags need two free slots for withdrawal");
                    if(view.Items.Any(s=>s.ItemId==sale.Stored.ItemId))return HoldCrossSale(sale,"A matching item is already in your inventory");
                    var payload=System.Text.Json.JsonSerializer.Serialize(new{sale.Stored.Container,sale.Stored.Slot,sale.Stored.ItemId,sale.Stored.Quantity,sale.Stored.Hq,Retainer=source});
                    crossRetrieval=(sale,current);
                    submittedSource=current;
                    attempted=true;
                    try
                    {
                        if(!pi.GetIpcSubscriber<ulong,string,bool>("AutoRetainer.InventoryPolicy.Retrieve").InvokeFunc(view.Character,payload))
                        {attempted=false;return HoldCrossSale(sale,"AutoRetainer declined the live withdrawal");}
                    }
                    finally{crossRetrieval=null;}
                    return StepResult.Waiting;
                }
                var after=InventoryView.ReadSlot(sale.Stored.Container,sale.Stored.Slot);
                if(after==submittedSource)return StepResult.Waiting;
                if(submittedSource==null||!StockTransition.Removed(submittedSource,after,1,true))return StepResult.Failed;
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
                    listings.Count>=20)return HoldCrossSale(sale,"Selling retainer or free market slot is unavailable");
                if(InventoryView.ListingSourceBlock(carried) is {} block)return HoldCrossSale(sale,block);
                refreshProtection();
                if(!CrossSaleEligible(carried,sale.Source,seller))return HoldCrossSale(sale,"Live sale or protection rules no longer permit the listing");
                Enqueue(carried,seller,false,true,(_,success)=>
                {
                    if(success)sale.Carried=null;
                    else sale.HoldReason="Listing attempt ended before acknowledgement; see the market decision";
                },crossSaleGuard:()=>CrossSaleActive&&CrossSaleEligible(carried,sale.Source,seller));
                return StepResult.Completed;
            },CanSkip:()=>true));
        }
    }

    public void EndCrossSales()
    {
        var remaining=crossSales.Where(p=>p.Carried!=null).Select(p=>view.Facts(p.Stored.ItemId)?.Name??p.Stored.ItemId.ToString()).ToArray();
        var held=crossSales.Count(p=>p.HoldReason!=null);
        crossSales.Clear();crossCharacter=0;crossWorld=0;crossRetrieval=null;
        if(remaining.Length>0)history("Cross-retainer sales left gear in your bags: "+string.Join(", ",remaining)+".");
        if(held>0||remaining.Length>0)
            notify($"Cross-retainer sales held {held} item(s). Gear still in your bags from this pass: {remaining.Length}. See the log for details.");
    }
}
