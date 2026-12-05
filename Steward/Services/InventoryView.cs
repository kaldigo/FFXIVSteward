using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Steward.Core;
using Sheets = Lumina.Excel.Sheets;

namespace Steward.Services;

public sealed unsafe class InventoryView
{
    private readonly IDataManager data;
    private readonly ICondition condition;
    private readonly Configuration config;
    private readonly InventoryMemory memory;
    private readonly Dictionary<uint,uint[]> outfits;
    private readonly (uint Row,uint Item)[] cabinet;
    private readonly HashSet<uint> topMateria;
    private readonly HashSet<uint> crafted;
    private readonly HashSet<uint> repeatableStarters=[];
    private readonly HashSet<uint> fishable;
    private readonly HashSet<uint> repeatableMaterials;
    private readonly HashSet<uint> questRewards;
    private readonly IReadOnlyDictionary<uint,SourceKind> nonEquipmentDuties=AcquisitionSources.Load("non-equipment-duty-sources.json");
    private readonly Dictionary<uint,DutyCurrencyKind> dutyCurrencies=[];
    private readonly HashSet<uint> cabinetItems;
    private readonly Dictionary<uint,ItemFacts> itemMetadata=[];
    private readonly IReadOnlyDictionary<uint,SourceKind> acquisitionSources=AcquisitionSources.Load();
    public Evidence Evidence { get; } = new();
    public SessionCollection SessionDresser { get; } = new();
    public List<Stock> Items { get; } = [];
    public HashSet<uint> NativeReferences { get; private set; } = [];
    public bool NativeReferencesKnown { get; private set; }
    public ulong Character { get; private set; }
    public bool NativeReferencesCached { get; private set; }
    public DateTimeOffset? NativeReferencesObservedAt { get; private set; }
    public bool NativeReferencesAvailable=>NativeReferencesKnown||NativeReferencesCached;
    public HashSet<ulong> Retainers { get; } = [];
    public Dictionary<ulong,string> RetainerNames { get; } = [];
    public uint World { get; set; }
    public uint ItemStackLimit(uint id)=>data.GetExcelSheet<Sheets.Item>().GetRow(id).StackSize;
    public IReadOnlyDictionary<uint,string> DisposalCategories { get; }
    public IReadOnlyDictionary<uint,(uint Icon,byte Major,byte Minor)> DisposalCategoryDetails { get; }
    public IReadOnlyDictionary<uint,string> SaleCategories { get; }
    public IReadOnlyDictionary<uint,(uint Icon,byte Major,byte Minor)> SaleCategoryDetails { get; }
    public IReadOnlyDictionary<uint,string> Categories { get; }
    public IReadOnlyDictionary<uint,(uint Icon,byte Major,byte Minor)> CategoryDetails { get; }
    public InventoryView(IDataManager data,Configuration config,InventoryMemory memory,ICondition condition)
    {
        Evidence.VerifiedRetainerCopy=VerifiedRetainerCopy;
        this.condition=condition;
        this.data=data;this.config=config;this.memory=memory;
        CategoryDetails=data.GetExcelSheet<Sheets.ItemUICategory>().ToDictionary(r=>r.RowId,r=>((uint)Math.Max(0,r.Icon),r.OrderMajor,r.OrderMinor));
        Categories=data.GetExcelSheet<Sheets.ItemUICategory>().Where(r=>!string.IsNullOrWhiteSpace(r.Name.ToString())).ToDictionary(r=>r.RowId,r=>r.Name.ToString());
        var saleNames = new Dictionary<uint,string>(Categories);
        var saleDetails = new Dictionary<uint,(uint Icon,byte Major,byte Minor)>(CategoryDetails);
        if(saleNames.Remove(SaleRule.OrchestrionRoll))
        {
            var roll = CategoryDetails[SaleRule.OrchestrionRoll];
            saleNames[SaleRule.FinishedRoll] = "Orchestrion rolls (finished)";
            saleNames[SaleRule.RollMaterial] = "Orchestrion roll materials (faded and blank)";
            saleDetails[SaleRule.FinishedRoll] = (25945, roll.Major, roll.Minor);
            saleDetails[SaleRule.RollMaterial] = (25958, roll.Major, roll.Minor);
        }
        var materiaGrades=data.GetExcelSheet<Sheets.Materia>()
            .SelectMany(row=>row.Item.Select((item,index)=>(Item:item,Grade:index+1,Family:row.RowId)))
            .Where(entry=>entry.Item.RowId!=0 && entry.Item.IsValid && entry.Item.Value.ItemUICategory.RowId==SaleRule.Materia)
            .ToLookup(entry=>entry.Grade,entry=>(Item:entry.Item.Value,entry.Family));
        var grades=materiaGrades.Select(group=>group.Key).OrderDescending().ToArray();
        topMateria=grades.Take(2).SelectMany(grade=>materiaGrades[grade]).Select(entry=>entry.Item.RowId).ToHashSet();
        if(grades.Length>=2 && saleNames.Remove(SaleRule.Materia))
        {
            var detail=saleDetails[SaleRule.Materia];
            saleNames[SaleRule.TopMateria]=$"Materia (top two grades: {grades[1]} and {grades[0]})";
            saleNames[SaleRule.OtherMateria]="Materia (all other grades)";
            saleDetails[SaleRule.TopMateria]=(materiaGrades[grades[0]].First().Item.Icon,detail.Major,detail.Minor);
            saleDetails[SaleRule.OtherMateria]=(materiaGrades[grades[^1]].First().Item.Icon,detail.Major,detail.Minor);
        }
        var disposalNames=new Dictionary<uint,string>(Categories);
        var disposalDetails=new Dictionary<uint,(uint Icon,byte Major,byte Minor)>(CategoryDetails);
        disposalNames[DutyCurrency.LegacyCategory]="Legacy normal raid and trial tokens";
        disposalDetails[DutyCurrency.LegacyCategory]=CategoryDetails[DutyCurrency.Miscellany];
        if(saleNames.ContainsKey(SaleRule.TopMateria))
        {
            disposalNames.Remove(SaleRule.Materia);disposalDetails.Remove(SaleRule.Materia);
            foreach(var id in new[]{SaleRule.TopMateria,SaleRule.OtherMateria})
            {disposalNames[id]=saleNames[id];disposalDetails[id]=saleDetails[id];}
        }
        DisposalCategories=disposalNames;DisposalCategoryDetails=disposalDetails;
        var latestExpansion=data.GetExcelSheet<Sheets.ExVersion>().Where(r=>!string.IsNullOrWhiteSpace(r.Name.ToString()))
            .Select(r=>r.RowId).DefaultIfEmpty().Max();
        var dutyRows=data.GetExcelSheet<Sheets.ContentFinderCondition>();
        foreach(var (id,duties) in DutyCurrency.Load())
            dutyCurrencies[id]=DutyCurrency.IsLegacy(latestExpansion,duties.Select(duty=>
            {
                if(!dutyRows.TryGetRow(duty,out var row)||!row.TerritoryType.IsValid)return (0u,false,false);
                var expansion=row.RequiredExVersion.RowId;
                return (expansion,!row.HighEndDuty&&!row.PvP&&!row.AllianceRoulette&&
                    row.TerritoryType.Value.ExVersion.RowId==expansion&&
                    (row.ContentType.RowId==5&&row.NormalRaidRoulette||row.ContentType.RowId==4&&row.TrialRoulette),row.AllowUndersized);
            }))?DutyCurrencyKind.Legacy:DutyCurrencyKind.Protected;
        SaleCategories = saleNames;
        SaleCategoryDetails = saleDetails;
        cabinet=data.GetExcelSheet<Sheets.Cabinet>().Where(r=>r.Item.RowId!=0).Select(r=>(r.RowId,r.Item.RowId)).ToArray();
        cabinetItems=cabinet.Select(c=>c.Item).ToHashSet();
        outfits=data.GetExcelSheet<Sheets.MirageStoreSetItem>().ToDictionary(r=>r.RowId,r=>new[]{r.MainHand.RowId,r.OffHand.RowId,r.Head.RowId,r.Body.RowId,r.Hands.RowId,r.Legs.RowId,r.Feet.RowId,r.Earrings.RowId,r.Necklace.RowId,r.Bracelets.RowId,r.Ring.RowId});
        crafted=data.GetExcelSheet<Sheets.Recipe>().Where(r=>r.ItemResult.RowId!=0).Select(r=>r.ItemResult.RowId).ToHashSet();
        fishable=AcquisitionSources.Fishable(
            data.GetExcelSheet<Sheets.FishParameter>().Select(r=>(r.Item.RowId,r.IsInLog)),
            data.GetExcelSheet<Sheets.SpearfishingItem>().Select(r=>(r.Item.RowId,r.IsVisible,r.TerritoryType.RowId)));
        var gatheringBases=data.GetExcelSheet<Sheets.GatheringPoint>().Where(r=>r.TerritoryType.RowId!=0)
            .Select(r=>r.GatheringPointBase.RowId).ToHashSet();
        var gatheringRows=data.GetExcelSheet<Sheets.GatheringPointBase>()
            .Where(r=>gatheringBases.Contains(r.RowId)&&r.GatheringType.RowId<4)
            .SelectMany(r=>r.Item).Select(r=>r.RowId).ToHashSet();
        var normalTasks=data.GetExcelSheet<Sheets.RetainerTask>().Where(r=>!r.IsRandom&&r.ClassJobCategory.RowId!=0)
            .Select(r=>r.Task.RowId).ToHashSet();
        repeatableMaterials=AcquisitionSources.RepeatableMaterials(
            data.GetExcelSheet<Sheets.GatheringItem>().Select(r=>(r.Item.RowId,gatheringRows.Contains(r.RowId))),
            data.GetExcelSheet<Sheets.RetainerTaskNormal>().Select(r=>(r.Item.RowId,normalTasks.Contains(r.RowId))));
        repeatableMaterials.UnionWith(materiaGrades.SelectMany(grade=>grade)
            .Where(entry=>AcquisitionSources.RepeatableMateria(entry.Family,entry.Item.ItemUICategory.RowId,
                !entry.Item.IsUntradable&&entry.Item.ItemSearchCategory.RowId!=0,topMateria.Contains(entry.Item.RowId)))
            .Select(entry=>entry.Item.RowId));
        var inspectionInputs=repeatableMaterials.Concat(fishable).ToHashSet();
        repeatableMaterials.UnionWith(AcquisitionSources.InspectionOutputs(
            data.GetExcelSheet<Sheets.HWDGathererInspection>().SelectMany(r=>r.HWDGathererInspectionData)
                .Select(r=>(r.RequiredItem.RowId!=0?r.RequiredItem.Value.Item.RowId:r.FishParameter.RowId!=0?r.FishParameter.Value.Item.RowId:0,
                    r.ItemReceived.RowId,(uint)r.AmountRequired)),inspectionInputs));
        var seedRows=data.GetExcelSheet<Sheets.Item>().Where(r=>r.AdditionalData.Is<Sheets.GardeningSeed>())
            .Select(r=>r.AdditionalData.RowId).ToHashSet();
        repeatableMaterials.UnionWith(data.GetExcelSheet<Sheets.GardeningSeed>()
            .Where(r=>seedRows.Contains(r.RowId)&&r.Item.RowId!=0).Select(r=>r.Item.RowId));
        foreach(var entry in data.GetSubrowExcelSheet<Sheets.GilShopItem>().SelectMany(r=>r))
        {
            if(entry.Item.RowId==0||!data.GetExcelSheet<Sheets.GilShop>().TryGetRow(entry.RowId,out var shop))continue;
            var item=entry.Item.Value;
            if(StarterEquipment.ReviewedStock(item.RowId,entry.RowId,shop.FestivalId,shop.Quest.RowId,
                entry.QuestRequired.Any(q=>q.RowId!=0),entry.AchievementRequired.RowId,entry.StateRequired,item.PriceMid))
                repeatableStarters.Add(item.RowId);
            if(AcquisitionSources.ReviewedGilMaterial(entry.RowId,item.EquipSlotCategory.RowId!=0,shop.FestivalId,shop.Quest.RowId,
                entry.QuestRequired.Any(q=>q.RowId!=0),entry.AchievementRequired.RowId,entry.StateRequired,item.PriceMid))
                repeatableMaterials.Add(entry.Item.RowId);
        }
        questRewards=data.GetExcelSheet<Sheets.Quest>().SelectMany(r=>r.Reward.Where(i=>i.Is<Sheets.Item>()).Select(i=>i.RowId)
            .Concat(r.OptionalItemReward.Select(i=>i.RowId))).Where(id=>id!=0).ToHashSet();
    }
    public bool DresserEligible(uint id)=>data.GetExcelSheet<Sheets.Item>().TryGetRow(id,out var row)&&row.IsGlamorous;
    public DresserDeposit DresserDepositFor(Stock source)
    {
        var manager=MirageManager.Instance();
        if(manager==null||!manager->PrismBoxLoaded)throw new InvalidOperationException("Live dresser contents unavailable");
        var stored=new List<StoredDresserOutfit>();
        for(var i=0;i<manager->PrismBoxItemIds.Length;i++)
        {
            var raw=manager->PrismBoxItemIds[i];
            if(!outfits.TryGetValue(raw%1000000,out var pieces))continue;
            var unlocked=new HashSet<uint>();
            for(var part=0;part<pieces.Length;part++)
                if(pieces[part]!=0&&manager->IsSetSlotUnlocked((uint)i,part))unlocked.Add(pieces[part]);
            stored.Add(new(raw%1000000,raw is >1000000 and <2000000,(uint)i,unlocked));
        }
        return DresserDeposit.Choose(source,outfits.Select(o=>new DresserOutfit(o.Key,o.Value)),stored);
    }
    public bool? LiveDresserContains(uint id)
    {
        var manager=MirageManager.Instance();
        if(manager==null||!manager->PrismBoxLoaded)return null;
        for(var i=0;i<manager->PrismBoxItemIds.Length;i++)
        {
            var raw=manager->PrismBoxItemIds[i]%1000000;
            if(outfits.TryGetValue(raw,out var pieces))
            {
                for(var part=0;part<pieces.Length;part++)
                    if(pieces[part]==id&&manager->IsSetSlotUnlocked((uint)i,part))return true;
            }
            else if(raw==id)return true;
        }
        return false;
    }
    private (uint Id,string Name)[]? searchableItems;
    public IReadOnlyList<(uint Id,string Name)> SearchItems(string query)
    {
        if(query.Length<2)return [];
        searchableItems??=data.GetExcelSheet<Sheets.Item>().Where(r=>r.RowId>0&&!string.IsNullOrWhiteSpace(r.Name.ToString())).Select(r=>(r.RowId,r.Name.ToString())).ToArray();
        return searchableItems.Where(i=>i.Name.Contains(query,StringComparison.OrdinalIgnoreCase)||i.Id.ToString()==query).Take(30).ToArray();
    }
    public bool IsUnique(uint id)=>data.GetExcelSheet<Sheets.Item>().TryGetRow(id%1000000,out var row)&&row.IsUnique;
    public ItemFacts? Facts(uint id)
    {
        id%=1000000;
        if(!itemMetadata.TryGetValue(id,out var facts))
        {
            if(!data.GetExcelSheet<Sheets.Item>().TryGetRow(id,out var row))return null;
            // IsGlamorous means dresser-compatible, not cosmetic-purpose gear.
            facts=new(id,row.Name.ToString(),row.EquipSlotCategory.RowId!=0,row.Rarity,row.LevelEquip,
                !row.IsUntradable && row.ItemSearchCategory.RowId!=0,cabinetItems.Contains(id),row.IsPvP?SourceKind.Special:SourceKind.Unknown,
                row.ItemUICategory.RowId,row.PriceLow,row.LevelItem.RowId==1,row.ItemAction.RowId!=0,topMateria.Contains(id),repeatableStarters.Contains(id))
                {RelicFamily=RelicEquipment.Family(id),DutyCurrency=row.EquipSlotCategory.RowId==0&&row.IsUntradable&&row.ItemAction.RowId==0&&
                    row.ItemUICategory.RowId==DutyCurrency.Miscellany?dutyCurrencies.GetValueOrDefault(id):DutyCurrencyKind.None};
            itemMetadata[id]=facts;
        }
        var source=config.Sources.GetValueOrDefault(id,repeatableStarters.Contains(id)||crafted.Contains(id)||fishable.Contains(id)||repeatableMaterials.Contains(id)?SourceKind.Ordinary:SourceKind.Unknown);
        if(!facts.Equipment&&source==SourceKind.Unknown)
            source=facts.DutyCurrency==DutyCurrencyKind.Legacy?(questRewards.Contains(id)?SourceKind.Special:SourceKind.NormalRaid):
                nonEquipmentDuties.GetValueOrDefault(id,questRewards.Contains(id)?SourceKind.Special:SourceKind.Unknown);
        source=AcquisitionSources.Merge(source,acquisitionSources.GetValueOrDefault(id));
        source=AcquisitionSources.Merge(source,config.DutySources.GetValueOrDefault(id));
        source=AcquisitionSources.Merge(source,facts.Source);
        return facts with{Source=source};
    }

    public long? UnlockStatus(uint id)
    {
        if(!data.GetExcelSheet<Sheets.Item>().TryGetRow(id,out var item))return null;
        if(item.ItemAction.RowId==0)return 4;
        var row=FFXIVClientStructs.FFXIV.Component.Exd.ExdModule.GetItemRowById(id);
        var state=UIState.Instance();
        return row==null||state==null?null:state->IsItemActionUnlocked(row);
    }
    public Func<Stock,ulong,bool>? StoragePlanAllows { get; set; }
    public Func<uint,ulong,long,bool>? RestoredGearEntrustAllows { get; set; }
    public ulong RestoredGearStorageTarget(uint item,IReadOnlyDictionary<ulong,int> reservedSlots)
    {
        var source=new Stock(item,false,1,0,0);
        foreach(var retainer in Retainers)
        {
            // Use a complete bell observation to plan a free slot. The real entrust validates capacity again.
            var bags=memory.ObservedBags(Character,retainer);
            if(bags==null||bags.Count+reservedSlots.GetValueOrDefault(retainer)>=175||StorageBlock(source,retainer,nativeEntrust:true)!=null)continue;
            try
            {
                if(RestoredGearEntrustAllows?.Invoke(item,retainer,bags.Where(s=>s.ItemId==item).Sum(s=>(long)s.Quantity))==true)
                    return retainer;
            }
            catch { return 0; }
        }
        return 0;
    }
    public string? StorageBlock(Stock source,ulong retainer,bool nativeEntrust=false)
    {
        var id=source.ItemId;
        var facts=Facts(id);
        if(facts==null||config.Rules.IsIgnored(facts))return "Unknown or globally excluded item";
        if(config.Rules.Keep.Contains(id)||config.Rules.QuantityReserves.GetValueOrDefault(id)>0)return "Keep-in-inventory override or quantity reserve";
        var block=config.Storage.Block(facts,Evidence,retainer,UnlockStatus(id));
        if(block!=null||nativeEntrust)return block;
        try{return StoragePlanAllows?.Invoke(source,retainer)==true?null:"Not selected by AutoRetainer's current entrust plan, storage role or quantity settings";}
        catch{return "AutoRetainer storage plan unavailable";}
    }

    public static int ReadyCollectionData()
    {
        var dresser=MirageManager.Instance();
        var ui=UIState.Instance();
        return (dresser!=null&&dresser->PrismBoxLoaded?1:0)|
            (ui!=null&&ui->Cabinet.IsCabinetLoaded()?2:0)|
            (dresser!=null&&dresser->GlamourPlatesLoaded?4:0);
    }

    public void Refresh(ulong character)
    {
        Evidence.InvalidateLive();
        Evidence.SessionDresserObservedAt=null;
        Evidence.DresserFreeSlots=null;
        Evidence.RelistingHolds.Clear(); // Legacy sale returns never grant collection/disposal protection.
        Evidence.PendingCollection=CollectionHolds.ForCharacter(config.PendingCollection,character);
        NativeReferencesKnown=false;
        if(Character!=character)
        {
            SessionDresser.Invalidate();
            Character=character;Evidence.Dresser.Clear();Evidence.Armoire.Clear();Evidence.Prices.Clear();Evidence.PublicOwnPrices.Clear();Evidence.References.Clear();
            Evidence.DresserKnown=Evidence.ArmoireKnown=Evidence.GearsetsReady=Evidence.ReferencesReady=false;
            NativeReferencesKnown=false;NativeReferences.Clear();Retainers.Clear();RetainerNames.Clear();
            Retainers.UnionWith(memory.Owners(character));
        }
        NativeReferencesCached=memory.TryNativePlates(character,out var savedPlates,out var savedAt);
        NativeReferences=savedPlates;NativeReferencesObservedAt=savedAt;
        Evidence.ReserveStocks.Clear();Items.Clear();Evidence.Gearsets.Clear();Evidence.GearsetsReady=false;
        memory.Apply(character,Evidence);
        if(character==0)return;
        var im=InventoryManager.Instance();if(im==null)return;
        foreach(var type in InventoryTypes())Read(type,Items);
        var gear=RaptureGearsetModule.Instance();
        var equippedInventory=im->GetInventoryContainer(InventoryType.EquippedItems);
        if(gear!=null && equippedInventory!=null && equippedInventory->IsLoaded)
        {
            foreach(var set in gear->Entries)
                if(set.Flags.HasFlag(RaptureGearsetModule.GearsetFlag.Exists))
                    foreach(var item in set.Items){if(item.ItemId!=0)Evidence.Gearsets.Add(item.ItemId%1000000);}
            List<Stock> equipped=[];Read(InventoryType.EquippedItems,equipped);
            foreach(var slot in equipped)Evidence.Gearsets.Add(slot.ItemId);
            Evidence.GearsetsReady=true;
        }
        var mm=MirageManager.Instance();
        if(mm!=null && mm->PrismBoxLoaded)
        {
            var empty=0;foreach(var id in mm->PrismBoxItemIds)if(id==0)empty++;
            Evidence.DresserFreeSlots=empty;
            var collected=new HashSet<uint>();var copies=new Dictionary<uint,int>();
            void AddCollected(uint id){collected.Add(id);copies[id]=copies.GetValueOrDefault(id)+1;}
            for(var i=0;i<mm->PrismBoxItemIds.Length;i++)
            {
                var id=mm->PrismBoxItemIds[i]%1000000;if(id==0)continue;
                if(outfits.TryGetValue(id,out var pieces))
                {for(var p=0;p<pieces.Length;p++)if(pieces[p]!=0 && mm->IsSetSlotUnlocked((uint)i,p))AddCollected(pieces[p]);}
                else AddCollected(id);
            }
            Evidence.Dresser=collected;Evidence.DresserCopyCounts=copies;Evidence.DresserKnown=true;
        }
        else if(SessionDresser.Read(character) is {} sessionCopies)
        {
            Evidence.Dresser=sessionCopies.Keys.ToHashSet();Evidence.DresserCopyCounts=sessionCopies;Evidence.DresserKnown=true;
            Evidence.SessionDresserObservedAt=SessionDresser.ObservedAt;
            Evidence.DresserFreeSlots=SessionDresser.FreeSlots(character);
        }
        if(mm!=null && mm->GlamourPlatesLoaded)
        {
            NativeReferences=[];
            foreach(var plate in mm->GlamourPlates)foreach(var id in plate.ItemIds)if(id!=0)NativeReferences.Add(id%1000000);
            NativeReferencesKnown=true;NativeReferencesCached=false;
            NativeReferencesObservedAt=DateTimeOffset.UtcNow;
            memory.ObserveNativePlates(character,NativeReferences,NativeReferencesObservedAt.Value);
            memory.TryNativePlates(character,out _,out var observedPlatesAt);NativeReferencesObservedAt=observedPlatesAt;
        }
        var ui=UIState.Instance();
        if(ui!=null && ui->Cabinet.IsCabinetLoaded())
        {
            Evidence.Armoire=cabinet.Where(c=>ui->Cabinet.IsItemInCabinet(c.Row)).Select(c=>c.Item).ToHashSet();Evidence.ArmoireKnown=true;
        }
        var rm=RetainerManager.Instance();
        if(rm!=null && rm->IsReady)
            {Retainers.Clear();foreach(var r in rm->Retainers)if(r.RetainerId!=0){Retainers.Add(r.RetainerId);RetainerNames[r.RetainerId]=r.NameString;config.OwnRetainers.Add(r.RetainerId);}}
        Evidence.ReserveStocks.AddRange(Items);
        if(rm!=null&&rm->IsReady&&Retainers.Contains(rm->LastSelectedRetainerId)&&RetainerTypes().All(t=>Loaded((uint)t)))
            {
                List<Stock> stocks=[],marketBlocked=[];foreach(var type in RetainerTypes())Read(type,stocks,marketBlocked);
                Evidence.ReserveStocks.AddRange(stocks);
                memory.ObserveRetainer(character,rm->LastSelectedRetainerId,stocks,marketBlocked:marketBlocked);
            }
        memory.ObserveCollection(character,Evidence);memory.Flush();
    }
    public static InventoryType[] InventoryTypes() => playerInventoryTypes;
    private static readonly InventoryType[] playerInventoryTypes = Enum.GetValues<InventoryType>().Where(t=>t is >= InventoryType.Inventory1 and <= InventoryType.Inventory4 || t.ToString().StartsWith("Armory",StringComparison.Ordinal)).ToArray();
    private string? VerifiedRetainerCopy(Stock source,ulong saleRetainer)
    {
        if(Character==0 || source.Quantity!=1 || !data.GetExcelSheet<Sheets.Item>().TryGetRow(source.ItemId,out var item) || !item.IsUnique)return null;
        var manager=RetainerManager.Instance();
        var finder=ItemFinderModule.Instance();
        if(manager==null || !manager->IsReady || finder==null || finder->CharacterContentId!=Character || finder->IsRequestUnfulfilled)return null;
        if(source.Container==(uint)InventoryType.RetainerMarket && (saleRetainer==0 || saleRetainer!=manager->LastSelectedRetainerId))return null;
        if(ReadSlot(source.Container,source.Slot)!=source)return null;

        // Item Finder's ordinary bag slots exclude listings, equipped gear and crystals.
        // Require current-session server data and keep HQ and NQ copies separate.
        uint exactId=source.ItemId+(source.Hq?1_000_000u:0u);
        foreach(var owner in manager->Retainers)
        {
            if(owner.RetainerId==0 || !config.Storage.RetainerEnabled(owner.RetainerId) ||
                !finder->IsRetainerCurrent(owner.RetainerId) ||
                !finder->RetainerInventories.TryGetValue(owner.RetainerId,out var entry,false) || entry.Value==null)continue;
            var ids=entry.Value->ItemIds;
            var slot=ids.IndexOf(exactId);
            if(slot<0 || entry.Value->ItemCount[slot]!=1)continue;
            if(owner.RetainerId==manager->LastSelectedRetainerId && condition[Dalamud.Game.ClientState.Conditions.ConditionFlag.OccupiedSummoningBell])
            {
                // During an open visit the live pages take precedence over an earlier search snapshot.
                var pages=RetainerTypes();
                if(!pages.All(t=>Loaded((uint)t)))continue;
                List<Stock> live=[];
                foreach(var page in pages)Read(page,live);
                if(!live.Any(s=>s.ItemId==source.ItemId && s.Hq==source.Hq && s.Quantity==1))continue;
            }
            return $"{owner.NameString} ({owner.RetainerId})";
        }
        return null;
    }
    public static InventoryType[] RetainerTypes() => retainerInventoryTypes;
    private static readonly InventoryType[] retainerInventoryTypes = [InventoryType.RetainerPage1,InventoryType.RetainerPage2,InventoryType.RetainerPage3,InventoryType.RetainerPage4,InventoryType.RetainerPage5,InventoryType.RetainerPage6,InventoryType.RetainerPage7];
    public static void Read(InventoryType type,List<Stock> target,List<Stock>? marketBlocked=null)
    {
        var im=InventoryManager.Instance();if(im==null)return;var inv=im->GetInventoryContainer(type);
        if(inv==null || !inv->IsLoaded)return;
        for(var i=0;i<inv->Size;i++)
        {
            var item=inv->GetInventorySlot(i);if(item==null||item->ItemId==0||item->Quantity<=0)continue;
            var stock=ReadStock(item,type,(ushort)i);
            target.Add(stock);
            if(marketBlocked!=null&&MarketRestriction(item)!=null)marketBlocked.Add(stock);
        }
    }
    private static Stock ReadStock(InventoryItem* item,InventoryType type,ushort slot)=>
        new(item->ItemId%1000000,item->Flags.HasFlag(InventoryItem.ItemFlags.HighQuality),(uint)item->Quantity,(uint)type,slot)
        {
            Spiritbound=type!=InventoryType.RetainerMarket&&item->SpiritbondOrCollectability!=0&&
                !item->Flags.HasFlag(InventoryItem.ItemFlags.Collectable)
        };
    public static Stock? ReadSlot(uint container,ushort slot)
    {
        var im=InventoryManager.Instance();if(im==null)return null;
        var type=(InventoryType)container;
        var bag=im->GetInventoryContainer(type);
        if(bag==null||!bag->IsLoaded||slot>=bag->Size)return null;
        var item=bag->GetInventorySlot(slot);
        return item==null||item->ItemId==0||item->Quantity<=0?null:ReadStock(item,type,slot);
    }
    public static bool Loaded(uint type)
    {
        var manager=InventoryManager.Instance();if(manager==null)return false;
        var container=manager->GetInventoryContainer((InventoryType)type);return container!=null&&container->IsLoaded;
    }
    public static bool PlayerLoaded()=>InventoryTypes().Where(t=>t!=InventoryType.ArmoryWaist).All(t=>Loaded((uint)t));
    public static bool? CarriesItem(uint id)
    {
        // Unique ownership includes equipped gear; never interpret an unloaded container as empty.
        var types=InventoryTypes().Where(t=>t!=InventoryType.ArmoryWaist).Append(InventoryType.EquippedItems).ToArray();
        if(types.Any(t=>!Loaded((uint)t)))return null;
        List<Stock> carried=[];
        foreach(var type in types)Read(type,carried);
        return carried.Any(s=>s.ItemId==id%1000000);
    }
    public static bool CanListStock(Stock stock)=>ListingSourceBlock(stock)==null;
    public static string? ListingSourceBlock(Stock stock)
    {
        var manager=InventoryManager.Instance();if(manager==null)return "Inventory is unavailable";
        var inventory=manager->GetInventoryContainer((InventoryType)stock.Container);
        if(inventory==null||!inventory->IsLoaded||stock.Slot>=inventory->Size)return "Source slot is not loaded";
        var item=inventory->GetInventorySlot(stock.Slot);
        if(item==null||item->ItemId%1000000!=stock.ItemId||item->Quantity!=stock.Quantity||
            item->Flags.HasFlag(InventoryItem.ItemFlags.HighQuality)!=stock.Hq)return "Source slot changed since planning";
        return MarketRestriction(item);
    }
    private static string? MarketRestriction(InventoryItem* item)=>
        item->Flags.HasFlag(InventoryItem.ItemFlags.Collectable)?"Collectable gear cannot be listed":
        item->SpiritbondOrCollectability!=0?"Spiritbonded gear cannot be listed":
        item->GlamourId!=0?"Gear with an applied glamour cannot be listed":null;
    public static int FreeBagSlots()
    {
        var manager=InventoryManager.Instance();if(manager==null)return 0;
        var count=0;
        foreach(var type in new[]{InventoryType.Inventory1,InventoryType.Inventory2,InventoryType.Inventory3,InventoryType.Inventory4})
        {
            var bag=manager->GetInventoryContainer(type);if(bag==null||!bag->IsLoaded)return 0;
            for(var i=0;i<bag->Size;i++)if(bag->GetInventorySlot(i)->ItemId==0)count++;
        }
        return count;
    }
    public uint[]? OutfitPieces(uint id)=>outfits.GetValueOrDefault(id);
    public int DresserCopies(uint id)
    {
        var mm=MirageManager.Instance();if(mm==null||!mm->PrismBoxLoaded)return 0;
        var count=0;
        for(var slot=0;slot<mm->PrismBoxItemIds.Length;slot++)
        {
            var raw=mm->PrismBoxItemIds[slot]%1000000;
            if(outfits.TryGetValue(raw,out var pieces))
            {for(var p=0;p<pieces.Length;p++)if(pieces[p]==id&&mm->IsSetSlotUnlocked((uint)slot,p))count++;}
            else if(raw==id)count++;
        }
        return count;
    }
}
