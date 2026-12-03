import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]/'Steward'
class FeatureWiring(unittest.TestCase):
    def test_dresser_preparation_precedes_travel_and_control(self):
        travel=(ROOT/'Plugin.Storage.cs').read_text().split('if(!storageRun.ArmoireOnly&&!storageRun.CleanupOnly&&!market.DresserOpen&&')[1]
        self.assertLess(travel.index('market.DresserPreparationReady()'),travel.index('nextDresserAttempt=Environment.TickCount64+60000'))
        self.assertLess(travel.index('market.DresserPreparationReady()'),travel.index('"Dresser"'))
        deposit=(ROOT/'Services/MarketQueue.cs').read_text().split('private void DepositOpenDresserCore()')[1]
        self.assertLess(deposit.index('DresserPreparationReady()'),deposit.index('AcquireManualCoordination()'))
        self.assertIn('item->GetConditionPercentage()<100',deposit)
        self.assertNotIn('item->GetConditionPercentage()!=100',deposit)

    def test_manual_dresser_trace_is_passive_and_guarded(self):
        trace=(ROOT/'Services/DresserTrace.cs').read_text()
        for forbidden in ['FireCallback(', 'ReceiveEvent(', 'ui.Click(', 'ui.Close(', '->Open(', 'StoreNewOutfit(', 'StoreExistingOutfit(']:
            self.assertNotIn(forbidden,trace)
        self.assertIn('120000',trace)
        self.assertIn('count++>=200',trace)
        self.assertIn('Math.Min(sizeof(AtkEventData),32)',trace)
        self.assertIn('UnregisterListener',trace)
        plugin=(ROOT/'Plugin.cs').read_text()
        gate=plugin.split('private bool CanTraceDresser()')[1].split('private void Save()')[0]
        self.assertIn('config.ExecutionEnabled||market.Queue.Running||ownsPostprocess',gate)
        self.assertIn('AutoRetainer.PluginState.IsBusy',gate)
        self.assertIn('if(dresserTrace.Active) dresserTrace.Tick(CanTraceDresser())',plugin)
        self.assertIn('dresserTrace.Dispose();StopQueue()',plugin)

    def test_withdrawal_capacity_counts_survive_live_refresh(self):
        queue=(ROOT/'Services/MarketQueue.cs').read_text()
        self.assertEqual(queue.count('StoragePolicy.CountWaitingForDresser(view.Items,previewJudge)'),2)
        self.assertNotIn('view.Items.Where(s=>judge(s)',queue)
    def test_planning_does_not_replace_submission_checks(self):
        queue=(ROOT/'Services/MarketQueue.cs').read_text()
        self.assertIn('StoragePolicy.PlanWithdrawals(stored,previewJudge,config.EffectiveFeatures.Enabled,DisposalSelected,collectionOnly,disposalOnly)',queue)
        self.assertIn('var decision=judge(stock);if(!config.EffectiveFeatures.Enabled(decision.Outcome))',queue)
        self.assertIn('if(InventoryView.ReadSlot(stock.Container,stock.Slot)!=stock)',queue)
        self.assertIn('if(!selected){history(',queue)
        plugin=(ROOT/'Plugin.cs').read_text().split('private string Evaluate')[1].split('private void Update')[0]
        self.assertIn('view.Refresh(player.ContentId);',plugin)
        self.assertIn('imports.RefreshReferences();',plugin)
        self.assertNotIn('tracked.Refresh',plugin)
        self.assertNotIn('imports.Refresh();',plugin)
    def test_dresser_selection_does_not_close_windows(self):
        ui=(ROOT/'Services/NativeUi.cs').read_text()
        self.assertNotIn('->DispatchItemEvent(',ui)
        self.assertIn('DresserSource.SelectionArguments(agentIndex)',ui)
        self.assertIn('Type=AtkValueType.UInt,UInt=arguments[i]',ui)
        self.assertIn('addon->FireCallback((uint)arguments.Length,values,true)',ui)
        self.assertIn('entry->UIntValues[1],entry->UIntValues[3],entry->UIntValues[4]',ui)
        self.assertIn('DresserSource.Find(rows,agentIndex,source)',ui)
        self.assertNotIn('StringValues',ui)
        self.assertNotIn('CallbackCore("MiragePrismPrismBoxCrystallize"',ui)
        deposit=(ROOT/'Services/MarketQueue.cs').read_text().split('private void DepositOpenDresserCore()')[1]
        for forbidden in ['ui.SelectDresserItem(', 'ui.ClickDresserConfirmation(', 'PromptText', 'ui.AdvanceDresserCategory(']:
            self.assertNotIn(forbidden,deposit)
        self.assertIn('view.LiveDresserContains(source.ItemId)',deposit)
        self.assertIn('DresserConfirmation.Acknowledge(source,live',deposit)
        self.assertLess(deposit.index('if(submitted)'),deposit.index('dresserStore.Submit('))
        self.assertIn('AutoRetainer.InventoryPolicy.OwnsControl',deposit)
        self.assertIn('judge(source).Outcome!=Outcome.CollectDresser',deposit)
        self.assertIn('TimeoutMs:30000',deposit)

    def test_collection_completion_resumes_storage_before_retry_timer(self):
        plugin=(ROOT/'Plugin.cs').read_text()
        transition=plugin.split('if(collectionPass&&!ownsPostprocess')[1].split('if(!ownsPostprocess&&!market.Queue.Running&&Environment.TickCount64>=nextAutomaticWork')[0]
        self.assertIn('!market.Queue.Running',transition)
        self.assertIn('AutoRetainer.PluginState.IsBusy',transition)
        self.assertIn('nextDresserAttempt=0;nextAutomaticWork=0',transition)
        storage=(ROOT/'Plugin.Storage.cs').read_text()
        self.assertNotIn('carriedCollection',storage)
        self.assertNotIn('carriedActions',storage)
        self.assertIn('Environment.TickCount64>=nextCollectionAttempt&&CollectionNeededFromView()',storage)
        flow=storage.split('private bool AutomaticStorageWork()')[1]
        self.assertLess(flow.index('CollectionNeededFromView()'),flow.index('NeedsCollectionVisit(false)'))
        self.assertIn('nextCollectionAttempt=Environment.TickCount64+5000',transition)

    def test_storage_starts_only_from_handoff_or_explicit_run(self):
        plugin=(ROOT/'Plugin.cs').read_text()
        self.assertNotIn('SetAutomatic',plugin)
        self.assertNotIn('Enable automation',(ROOT/'Plugin.Settings.cs').read_text())
        stop=plugin.split('private void StopQueue()')[1].split('private void Stop()')[0]
        self.assertIn('storageRun.End()',stop)
        postprocess=plugin.split('private void Postprocess(')[1].split('private void FinishPostprocess()')[0]
        self.assertIn('BeginStorageRun(pi.GetIpcSubscriber<ulong,bool>("AutoRetainer.InventoryPolicy.OwnsHandoff")',postprocess)
        idle=plugin.split('dungeonSources.Tick();')[1].split('if(overflowPass &&')[0]
        self.assertLess(idle.index('storageRun.Allows'),idle.index('AutomaticStorageWork()'))
        self.assertLess(idle.index('storageRun.Allows'),idle.index('market.DepositOpenDresser()'))
        self.assertLess(idle.index('storageRun.Allows'),idle.index('market.CleanupDresser()'))
        storage=(ROOT/'Plugin.Storage.cs').read_text().split('private bool AutomaticStorageWork()')[1]
        self.assertLess(storage.index('storageRun.Allows'),storage.index('"AutoRetainer.InventoryPolicy.Run"'))
        manual=plugin.split('private void Run(')[1].split('public void Dispose()')[0]
        self.assertIn('if(result)BeginStorageRun',manual)

    def test_native_dresser_binding_and_source_guards(self):
        native=(ROOT/'Services/NativeDresserStore.cs').read_text()
        self.assertIn('target==body',native)
        self.assertIn('InventoryType.Invalid',native)
        self.assertIn('StoreNewOutfit(plan.Target,containers,slots)',native)
        self.assertIn('StoreExistingOutfit(plan.Target,containers,slots)',native)
        self.assertIn('source.Quantity!=1',native)
        queue=(ROOT/'Services/MarketQueue.cs').read_text().split('private void DepositOpenDresserCore()')[1]
        self.assertIn('view.DresserEligible(source.ItemId)',queue)
        self.assertIn('InventoryView.ReadSlot(source.Container,source.Slot)!=source',queue)

    def test_permissions_and_review_are_gated_without_changing_rules(self):
        plugin=(ROOT/'Plugin.cs').read_text()
        self.assertIn('(legacyDiscard||config.EffectiveFeatures.Allows(action,decision.Outcome))&&ActionPolicy.Allows(',plugin)
        self.assertIn('action=="Discard"&&stock.Container<4&&LegacyDutyDiscardSelected',plugin)
        self.assertIn('DutyCurrency.CanDiscard(token,decision)',plugin)
        review=(ROOT/'Plugin.Review.cs').read_text()
        self.assertIn('if(!config.Features.Enabled(decision.Outcome)&&!(decision.Outcome==Outcome.Dispose&&config.LogDisposal))',review)
        self.assertIn('"FeatureDisabled"',review)
        self.assertNotIn('Features',(ROOT/'Core/Rules.cs').read_text())
    def test_collection_and_sales_are_independent(self):
        queue=(ROOT/'Services/MarketQueue.cs').read_text()
        withdrawal=queue.split('private void WithdrawForOtherActionsCore')[1].split('public void CleanupDresser')[0] if 'private void WithdrawForOtherActionsCore' in queue else queue.split('public void WithdrawForOtherActions')[1].split('public void CleanupDresser')[0]
        self.assertNotIn('SalesEnabledFor',withdrawal)
        self.assertIn('config.EffectiveFeatures.Enabled',withdrawal)
        self.assertIn('else if(scope!="List" && config.EffectiveFeatures.Repricing)',queue)
        self.assertIn('if(cached.NeedsComparison)Enqueue(',queue)
        self.assertIn('if(scope!="Reprice" && config.EffectiveFeatures.NewListings)EnqueueListingPump',queue)
        self.assertIn('config.EffectiveFeatures.CanRestore',(ROOT/'Services/MarketQueue.Storage.cs').read_text())
    def test_native_rotation_and_return_recheck_toggles(self):
        rotation=(ROOT/'Services/MarketQueue.Rotation.cs').read_text()
        self.assertIn('!config.EffectiveFeatures.NewListings||!config.EffectiveFeatures.Rotation',rotation)
        self.assertIn('ruleReturn?!config.EffectiveFeatures.ListingReturns:!config.EffectiveFeatures.Rotation||!config.EffectiveFeatures.NewListings',rotation)
        self.assertIn('!config.EffectiveFeatures.ListingReturns',(ROOT/'Services/MarketQueue.Returns.cs').read_text())
