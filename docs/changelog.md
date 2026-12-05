## Dresser cleanup storage fallback

Gear with missing or stale sale data can leave the dresser when an AutoRetainer storage plan and observed retainer space are available. The existing entrust pass moves restored gear; protected last copies and disposal holds still apply.

## Glamour keep-list filters

Limit Aetherloom protection to starred designs and optionally exclude Market Board gear or normal dungeon and normal raid drops from Eorzea Collection protection.

## Dispose of eligible spiritbound copies

Sale protection now checks binding on the individual copy. Confirmed spiritbound gear uses the normal collection and disposal rules without a Market Board price hold. Older retainer snapshots prompt a live inventory check when binding is unknown.

## Cross-retainer listing skips

Remember native market restrictions on retainer bag items, including spiritbond and glamour, so those items stay out of later cross-retainer plans. Record each live hold in the log and show one summary for the pass. Uncertain submissions still stop for review.

## Legacy normal raid and trial tokens

An opt-in non-equipment disposal category covers verified normal-duty exchange tokens from previous expansions when their source duties currently allow unrestricted parties. Current, Savage, Extreme, Alliance, and unverified tokens stay outside this category. The existing AutoRetainer storage plans still handle ordinary currency storage.

## Cross-retainer source selection

The Market quick action considers eligible gear left on the selected sources after their own market passes, even when a source has open slots. Other eligible retainers can sell that gear from their spare slots.

## Typical sale prices and spare market slots

Use the median when a complete sales history has at least three transactions of the same quality and its reported average is at least five times the median. Existing sale floors and disposal protections still apply.

Enable cross-retainer sales in Market settings and choose gear sources. The Market quick action uses spare market slots after local stock, with logged estimates in log-only mode. Ordinary retainer and rule exclusions still apply, and dedicated strategy retainers are outside this flow.

## AutoRetainer connection requests

Attach on login, explicit reconnect or AutoRetainer's readiness event. A connected policy still renews its safety lease, independently of inventory scans and review. Version and migration checks run on attachment or configuration changes.

## Inventory and review scheduling

Read full inventory and imports at login, when Steward is opened, and when a workflow needs a fresh plan. The connection heartbeat keeps running independently. Developer review records one snapshot per request or workflow entry and continues logging decisions at the live policy gate. Price prefetch uses the last known candidate IDs without re-reading inventory.

## Repeatable materia acquisition

Recognize active lower-grade materia from the native materia sheet as repeatable, even when also awarded by a quest. Existing top-grade permissions and sale filters are preserved.

## Relic weapons and tools

Original equipment in the reviewed Zodiac, Anima, Eureka, Resistance, Manderville, Phantom, Skysteel, Splendorous and Cosmic series is protected from sale, disposal and dresser cleanup. Native retainer plans can store it. The index uses exact item IDs from the installed game Item and ARR Relic sheets, including all 88 Cosmic prototype IDs. Replicas use the regular rules.

## Verified zero sales

A fresh, resolved Universalis response with an observed zero-sales history now rejects the sale rule and lets eligible items use the configured disposal methods. Combined pricing requires zero sales for both qualities. Missing, stale and incomplete data still hold disposal.

## Materia disposal categories

Disposal permissions now split materia into the top two grades and all other grades, using the same grade classification as sale rules. Existing all-materia permission maps to both selections; no new permissions are enabled by default. Protection and sale eligibility still take priority. Review logs identify the selected tier.

## Starter equipment glamour filters

The level-one and item-level-one glamour filters now exclude 100 reviewed ordinary starter pieces, only with verified unrestricted stock in reviewed shops. Saved outfits, common glamour, manual keep/collection, gearsets, pending holds and acquisition protections remain unchanged. No automatic settings changes. Dresser cleanup evaluates the same exception before restoring unprotected pieces.

## Collected surplus discard

Added an optional final discard stage to the full cleanup pass. Only nonmarketable surplus gear with a verified collection copy can qualify. A completed in-game GC inspection must offer no seals, and the item must have no NPC sale value or desynthesis support. The option defaults off and follows log-only, Demo mode, gearset, keep and other protection rules.

# Workflow presets

Respect AutoRetainer normal-run workflow presets for market, collection, storage, dresser cleanup and disposal. Preset restrictions narrow execution only; saved features and collection protections stay unchanged. Preserve the mask through follow-up work and skip post-dresser entrust when excluded.

## Optional saved outfit sources

Steward detects Glamaholic and Aetherloom independently. Uninstalled sources are skipped. If an installed, selected source cannot be read, protected actions wait for its data.

## Aetherloom designs

Add optional Aetherloom designs as a saved-outfit reference alongside Glamaholic. Enable it in Glamour settings to include wardrobe equipment in existing collection protection.

## Retainer visit planning

Use per-retainer bag observations and current carried stock to skip idle retainer visits. Explicit market inspection remains available.

## Glamour storage

Collection runs can visit the armoire to verify ownership before collecting retainer gear. Steward remembers verified dresser capacity after closing it for the current session, responds sooner between visits, and reports confirmed transfers on manual storage checks. Collection sweeps visit retainers with eligible stock, deposit a carried batch at an open dresser first, and stop retrying a sweep that confirmed no withdrawals.

## Steward settings window

Steward now uses the shared AetherglassUI window. Activity, Inventory, Market, Collection and Setup keep related work on one page. Search settings across collapsed groups and edit sale rules, category selections and collection policies in place. Existing settings and execution holds carry over.

## 0.1.0.86

Added scaled margins around the settings workspace and inset controls within their rows. The header now uses the packaged neon Steward artwork.

## 0.1.0.85

Redesigned the Steward window for regular and compact layouts. Inspect carried-item decisions by outcome, compare sale-rule thresholds, and review collection status and market proposals. Manual passes, protection settings, disposal permissions and the dedicated retainer strategy are available from the task navigation.

## 0.1.0.84

Sale rules can select the highest two materia grades separately from all other materia. Existing whole-materia selections cover both groups.

## 0.1.0.83

Unique gear held solely for an uncertain acquisition source can follow the normal sale and disposal rules when another exact copy is verified in an owned storage retainer's bags this login. Review messages identify the retainer keeping the copy.

## 0.1.0.82

Use the bell's Market icon for all eligible retainers or choose one retainer, listings only, repricing only, or a read-only withdrawal and rotation review. Glamour and disposal menus support scoped passes without changing your settings.

## 0.1.0.81

Sale rules can include or exclude finished orchestrion rolls separately from faded copies, blanks and other roll materials. Existing whole-category selections cover both.

## 0.1.0.80

Check live armoire ownership for missing cabinet items when the dresser is closed. Limit automatic cabinet trips to carried candidates, once per item per storage run.

## 0.1.0.79

Use compact icon buttons for the new manual bell actions, with hover tooltips matching the existing retainer toolbar.

## 0.1.0.78

Add Store glamours, Clean dresser and Dispose inventory to the retainer list. Each button runs its own enabled work after the manual bell interaction closes. Storage preserves existing dresser entries. Dresser cleanup uses protected restoration, armoire migration and follow-up entrust. Inventory disposal uses the existing batch-cleanup safeguards. Requires AutoRetainer 4.6.3.29 for these buttons.

## 0.1.0.77

Add an editable stack mix to the experimental strategy: set dyes per stack and number of stacks, add/remove groups, and review total listings and dye count before applying. Validate the 20-listing cap, unique sizes and game item-stack limit. Existing configurations retain 10 stacks of 5, 5 of 2 and 5 singles. New listings use the configured quotas; existing listings are not withdrawn or resized merely because the mix changes. Includes the price controls from 0.1.0.76.

## 0.1.0.76

Add minimum selling price, reset price and undercut amount inputs to Experimental strategies. Draft edits apply together with Apply prices; Reset edits restores the active values. Validate price bounds and reset-versus-minimum before saving. Show active values and explain each control; strategy descriptions now reflect the configured reset instead of a fixed 45,000 gil. Applying prices replans pending work without starting automation or changing protections.

## 0.1.0.75

Separate Allagan Market cache validity (default 24 hours, configurable on Sale rules / Price data) from the Universalis sale-summary refresh interval. Cached unchanged prices skip comparison; proposed changes still require verified native competition. Within one retainer pass, skip opening duplicate selling windows when a complete recent shared comparison already proves no permitted price change. Preserve live protection/source checks, own-retainer filtering, quality modes, floors and silver alerts. Logs identify cache age settings and pre-window skips.

## 0.1.0.74

Ordinary repricing now waits and rechecks missing or stale sale statistics within the same retainer visit, before opening a selling window. A shared 25-second budget bounds delays across the entire pass; fresh but unusable data and protection holds remain skips. Background fetching continues normally. Log deferred/resumed checks and explicit eligibility, price-floor, own-price and already-cheapest skip reasons with retainer and slot context. Experimental strategy behaviour is unchanged.

## 0.1.0.73

Do not add a dresser inspection trip solely because cleanup is enabled. Cleanup still runs during a collection visit or an explicitly requested dresser run. Collection travel uses cached positive ownership to avoid revisiting already-collected items, without relaxing live disposal/removal checks. Non-armoire items no longer trigger armoire trips to refresh missing observations.

## 0.1.0.72

Replace listing-withdrawal menu callbacks with FFXIVClientStructs' native return-to-retainer-inventory binding. Preserve exact source, selected retainer, capacity, rule/protection and control checks. Native return codes do not count as completion: wait for listing removal and matching retainer quantity growth, holding uncertain submissions without retry. Keep Market Buddy coordination and log the native result and destination evidence.

## 0.1.0.71

Withdraw listings to retainer inventory using the localized Return to Retainer Inventory entry. Wait for menu contents, decode formatted text, require a unique enabled entry, and log actual entries on failure. Verify destination capacity and exact retainer quantity growth together with source removal; player bag growth is no longer used. Keep all ownership, protection and uncertain-submission checks.

Lower the default experimental silver floor to 40,001 gil. Apply the requested one-time update to Skaenwyda's saved 44,001-gil floor on reload, preserving custom settings, the 45,000 reset and five-gil undercut.

## 0.1.0.70

Validate listing context menus through the native context agent owner and exact selected listing row. Top-level menus with zero parent/host IDs no longer fail ownership solely for that reason. Use the same ownership check for closing the menu so skipped returns do not block later items. Retain source, scope, rule, submission and inventory acknowledgement protections.

## 0.1.0.69

Treat listing-return callbacks as dispatch, checking the resulting context menu and exact listing removal plus inventory growth for acknowledgement. Skip known failures before withdrawal submission without a character-wide hold; retain holds after any possible submission. Log the precise failed gate, phase, source, native row/menu identity and quantities. Apply recoverable skips to listing/repricing checks and comparison timeouts too; mark the failed source rejected and continue filling slots. Cancellation never starts fresh work. Existing sale/protection rules are unchanged.

## 0.1.0.68

Preserve exact dresser ownership verified at a complete, idle native close for the current login, invalidating it on reopen, uncertainty, logout, character change and reload. Never promote disk cache ownership to disposal permission. Log proof provenance. Finish the owned AutoRetainer scheduler handoff after dresser and storage work, including zero-restoration passes.

## 0.1.0.67

Allow safe native entrusting when collection ownership is cached or unavailable, retaining inventory exclusions, gearsets, explicit protections and disposal checks. After confirmed dresser restoration, request one native AutoRetainer storage pass once collection work finishes; never repeat for unique conflicts. Requires the matching AutoRetainer update for the follow-up route.

## 0.1.0.66

Protect unresolved non-equipment from automatic sales as well as disposal, before evaluating sale rules. Special and quest-reward classifications also preserve all copies regardless of item/category disposal permissions. Add regression coverage for matching sale rules and protected duplicate stacks. No live settings or execution holds are changed.

## 0.1.0.65

Recognise mining/botany items on located gathering nodes, targeted non-random retainer ventures, seed-backed garden crops and inspection conversions from verified gathered inputs and reviewed permanent city-supplier material stock as repeatable acquisition sources. These materials retain sale-rule and disposal-category checks instead of being held as unknown. Identify non-equipment quest rewards and recorded duty drops, distinguishing normal duties from special/high-end rewards. Verified repeatable material sources take precedence over incidental reward routes; mixed duty-only sources retain the strongest protection. Genuinely unknown sources remain held. No live settings are changed.

## 0.1.0.64

Recognise fish in the game fishing log and visible spearfishing records as repeatable acquisition sources. Ordinary fish no longer fall into the unknown-source disposal hold. Preserve special-source precedence, sale rules, explicit category permissions and all existing protection checks. Validated all 14 fish/kelp types from the recorded disposal pass against local game data. Includes the non-equipment protection fix from 0.1.0.63.

## 0.1.0.63

Protect non-equipment with unknown acquisition from disposal, independently of item/category permissions. Preserve special and difficult-to-replace non-equipment rewards from disposal and automatic sales, including duplicates; glamour-filter settings cannot disable these holds. Show the acquisition hold in review evidence and clarify category permissions. Known repeatable items retain ordinary sale and disposal rules. No live settings or execution holds are changed. Automated protection tests pass; verify updated proposals in log-only before enabling disposal.

## 0.1.0.62

Pace fresh in-game market searches with a three-second gap after requests/responses, shared across items and retainer passes. Detect rate-limit status 0x70000003 immediately and retry the same item up to twice after a five-second cooldown. Preserve complete-result validation and per-stack submission checks; cached comparisons for additional stacks bypass the search delay. Bound retry time and keep rate-limited items held rather than treating failures as empty markets.

## 0.1.0.61

Dispatch retainer price and quantity updates without treating the callback return as acknowledgement. Require matching agent and displayed numeric values before final submission, with a bounded readback wait. Add specific listing failure reasons and state diagnostics, plus distinct dispatch, submit and confirmed-listing records so unconfirmed actions are distinguishable in the logs.

## 0.1.0.60

Remove the unreliable WaitingForListings gate that prevented Compare Prices from opening. Observe the game's search response status and expected result count, then require matching complete native and network listings before pricing. Missing, failed, stale or partial responses remain holds; empty-market pricing requires an explicit successful zero-result response. Preserve per-stack protections, comparison reuse and own-retainer filtering.

## 0.1.0.59

Read live price comparisons from the completed native search result list, tied to a newly observed request, instead of requiring equality between network packet and native request counters. Preserve result completeness, item/seller identity, own-price protection and final submission checks. Supply initialized button-event data for addon listeners and log detailed native state when a comparison is held. Add regression coverage for stale, partial, malformed, empty and wrapped-request results. In-game listing acceptance remains to be tested.

## 0.1.0.58

Add an optional lower-priority tier to sale rules, with presets of 20,000 gil for general items and 500 gil each / 2,500 per stack for materials. Normal-priority stock fills slots first, including before lower-value split remainders. Eligible lower-tier items remain protected for sale; activity requirements and other protections still apply. Use the lower floors consistently for listing, repricing and existing-listing checks. Lower-priority stock cannot rotate out normal-priority listings. Existing rules remain unchanged until the tier is enabled.

## 0.1.0.57

Use Allagan Market's cache to skip unchanged listing comparisons and log repricing decisions. Show provisional silver strategy price increases, decreases and below-floor buyout alerts from cached competition. Share a complete identified comparison across an item's stacks within the current pass, with bounded freshness and all per-stack protections preserved. Unknown or own-price cache entries still require a comparison. Log-only remains read-only.

## 0.1.0.56

Defer Steward storage travel while AutoDuty owns the run, expire previous follow-up travel permission and leave glamour collection items on retainers for later. Preserve native AutoRetainer GC execution and disposal protections, including the managed-discard prohibition. Add coordination regression checks; live AutoDuty acceptance remains to be tested.

## 0.1.0.55

Dresser cleanup skips unique items already carried in bags, armoury or equipped, warns the player and continues. Recheck live ownership before restoration and wait when inventory is unavailable. Close the dresser after automatic storage work finishes; do not close pending confirmations or active operations.

## 0.1.0.54

Require AutoRetainer standalone capability 5 and explain disconnected behaviour. Permit clean disconnect with saved collection holds retained for reconnection, while keeping uncertain-transaction holds. Skaenwyda remains excluded from storage and ordinary sales, with native ventures and gil enabled in AutoRetainer. Requires AutoRetainer 4.6.3.23.

## 0.1.0.53

Remove the master Enable automation switch: enabled features follow AutoRetainer, with log-only and genuine inventory-review holds retaining their gates. Settings edits replan pending decisions without switching participation off or cancelling acknowledgement of a submitted action. Report and skip verified unsubmitted item failures; preserve uncertain-submission, journal-save and cleanup holds. Clear operation journals for safe cancellation so rejected items cannot block the next login.

## 0.1.0.52

Remove duplicate storage assignments from Steward. Ordinary entrust follows AutoRetainer's selected plan; protected overflow and previews query the current AutoRetainer plan. Migrate the currency storage role once into AutoRetainer. Add opt-in non-equipment disposal categories on the Storage page, preserving sale priority, reserves, exclusions, price-data holds and native disposal controls. Review evidence records the item or category permission. Requires AutoRetainer 4.6.3.21.

## 0.1.0.51

Keep housing items in their assigned storage categories regardless of marketability, using the same Housing grouping as the category selector. Nonmarketable furniture no longer goes to the currency retainer. Preserve all storage exclusions and protection checks. Existing stored items are not moved automatically.

## 0.1.0.50

Route all equipment by its assigned storage category regardless of marketability. Limit the currency retainer to currencies and nonmarketable non-equipment, preserving gearset, item/category, retainer and unlock exclusions. Clarify the storage labels and help text. Existing category assignments apply without editing live AutoRetainer settings; items already stored are not moved automatically.

## 0.1.0.49

Wait 500 ms and retry at most twice after a dresser restoration explicitly returns false (no command submitted). Require unchanged source identity, stored-part bytes and source/destination counts, plus fresh protection and control checks; accepted or uncertain submissions never retry. Log every retained dresser entry and its rule reason so skipped items can be distinguished from unprocessed items after a stop. Native acceptance remains pending.

## 0.1.0.48

Resolve queued dresser restoration sources against current positions after each removal. Verify exact dresser-copy loss and player-copy gain rather than assuming positions remain stable, wait for transient loading, hold already-carried unique items, and report precise preflight/native/acknowledgement failures. Preserve per-action last-copy protection and verify the owned control lease. The reported Eternal Shade stop has insufficient diagnostics to prove its cause; in-game acceptance remains pending.

## 0.1.0.47

- Add explicit Run full cleanup / `/steward cleanup`: AutoRetainer visits included retainers, Steward withdraws approved disposal candidates, and AutoRetainer runs enabled GC, desynthesis and sale actions before returning for another batch. No venture timing requirement, market listing or glamour removal is introduced by this pass.
- Keep GC-first priority and per-item live checks. Count only confirmed withdrawals and disposal acknowledgements. Stop on no progress, outstanding GC candidates, method failures, capacity, lost permission, cancellation, or the bounded batch limit. Unique duplicates wait for a later batch.
- Require the companion cleanup capability and AutoRetainer's return-travel configuration for GC batches. Start is explicit, blocked in log-only/demo mode, and never resumed on plugin load. Retainer exclusions include the manual/gil-only retainer. Stop full cleanup also disables Steward automation.
- Core, integration and build checks cover the new cycle; the full live retainer-to-disposal-to-return loop still needs in-game acceptance.

## 0.1.0.46

- Enabling automation now waits for an actual AutoRetainer retainer handoff. It no longer starts a dresser, armoire, cleanup or overflow run from the idle timer. Explicit Run now actions still work, and authorized collection can finish its withdrawal/storage stages. Run permission is not saved and is cleared when stopped, completed, or automation is re-enabled.
- Check carried glamour gear for required repairs and missing glamour prisms before requesting the dresser route. Report what needs attention and resume the authorized pass when it is ready; self-repaired gear above 100% condition remains eligible.
- Regression coverage includes idle enable/reload, owned handoffs, character changes, stop/re-enable, manual runs, and repair/prism preparation. In-game acceptance remains pending.

## 0.1.0.45

- Fix ordinary dresser binding resolution: Dalamud's single-match scanner follows leading call instructions. Use literal multi-match scanning and require exactly one body and caller match before verifying their agreement.
- Add production-binding regression checks reproducing the scanner behaviour and holding missing, ambiguous or disagreeing signatures.
- The 0.1.0.44 live test confirmed two new-outfit deposits. Ordinary deposits stopped before submission; existing-outfit additions remain unverified in game.

## 0.1.0.44

- Replace ordinary dresser row selection and confirmation clicks with a verified MirageManager member-function binding. Both function and caller signatures must agree; unavailable bindings hold storage.
- Use existing native outfit calls to create outfits and fill missing pieces in matching-quality outfits. Submit one approved inventory source at a time.
- Preserve live protection checks, gearset exclusions, owned AutoRetainer coordination, repair/prism requirements and reserved dresser space. Require source removal plus live collection ownership before acknowledging each deposit; uncertain submissions are never retried automatically.
- Log the ordinary, new-outfit or existing-outfit route and confirmed transfer for the upcoming in-game test. Automated and static verification are complete; live acceptance of these three routes is not yet established.

## 0.1.0.43

- Fix the native crash when selecting a dresser item. The generic list-event helper omitted the tree-item pointer required by the dresser. Submit the exact unsigned callback payload used by the game's ordinary left-click handler instead.
- Preserve native source/category validation, confirmation ownership, final protections and source/destination acknowledgement. Crash-recovery review holds remain in place.
- The preceding live run confirmed 31 withdrawals and prompt return travel; it crashed on the first dresser selection before confirmation. Automated checks cannot establish live native acceptance.

## 0.1.0.42

- Restore retainer collection when eligible gear is already in player inventory or the armoury chest. Existing carried gear no longer prevents missing-copy withdrawals; space, duplicate and protection checks remain.
- Select the dresser source category for each inventory container and wait for native list rebuilding. Match item rows using agent index, source container and slot instead of display names or row order.
- Preserve immediate return after withdrawal passes, including long-running passes. Add retainer/source/player-count evidence to withdrawal logs.
- Automated checks pass; the complete live cycle still needs in-game acceptance. Disposal settings and AutoRetainer's executor are unchanged; outfit-conversion windows remain held.

## 0.1.0.41

- Correct ordinary dresser storage using the recorded manual list-click, owned Yes/No, and inventory/dresser acknowledgement flow. Resolve tree entries independently of agent rows, which exclude headers.
- Bind dresser confirmations and cancellation to the exact selected source and agent context; parentless ordinary confirmations no longer fail ownership checks. Protection and live completion checks remain mandatory.
- Resume collection storage immediately when the AutoRetainer withdrawal pass finishes, clearing the earlier visit's retry timer. Finish carried collection batches before starting another sweep.
- Automated regression checks cover confirmation identity and delayed transfer evidence. Live multi-item acceptance is still required; outfit conversion remains held.

Add an opt-in, read-only manual dresser trace (`/steward trace dresser`, `/steward trace stop`) to capture ordinary-item UI events, exact selection and confirmation ownership without automation. Two-minute / 200-record limit; requires idle/off automation and preserves the execution-review hold. Full-flow audit identifies a stale return-route cooldown and distinguishes ordinary items from the outfit-only reference implementations. This diagnostic build does not fix or enable automatic dresser storage. No protection/settings changes.

Reduce entrust work without relaxing live protection: permission checks refresh current inventory and glamour references, while price/import/prefetch processing stays on its normal background cadence. Plan collection and overflow from one refreshed snapshot, then revalidate each source before submission. Do not queue disposal withdrawals that AutoRetainer has not selected. Request AutoRetainer collection visits when live storage observations are missing instead of waiting for the user to open storage first. Select dresser items without closing the selection window; tolerate the bounded selection-to-confirmation transition while preserving exact source, confirmation ownership and destination acknowledgement checks. Compared GlamourLog's native storage implementation and bulk-only IPC; no bulk bypass or copied AGPL implementation. Both plugin updates are required. In-game acceptance remains pending; AutoRetainer activation lifecycle integration remains the recorded final-release blocker.

Improve dresser failure diagnostics: record the selected item, source slot and actual window ownership/readiness at the rejected step. Correct the misleading cancellation error when the dresser selection window has disappeared but no confirmation remains. Cancellation and submission still require the original confirmation owner. This diagnostic update does not claim to resolve the unverified in-game deposit failure. Navigation and existing automation/protection settings are unchanged.

Fix collection withdrawal planning stopping after selecting a retainer: count waiting dresser items from captured candidates while retaining live protection checks. Apply the fix to both initial planning and pre-transfer capacity checks. Preserve transaction holds and log full exception details for future failures. Existing automation, disposal and protection settings are unchanged. In-game acceptance remains pending. Following AutoRetainer activation for all background collection/storage work remains a final-release requirement, not a capability of this update.

Fix decoded retainer names in storage progress labels and keep the window closed on startup/reload. Publish the previously tested collection/storage exclusions, persistent protection handling, disposal-route logging, turnover-based sale rotation, optional dedicated dye strategy, and confirmed-empty-market Universalis-average fallback. Requires AutoRetainer storage capability 3 for automatic execution. Existing feature settings are preserved; no automation is enabled by this update. In-game collection acceptance remains pending.

Replace category checkboxes with clickable icon buttons: blue highlights for selected categories and amber borders for partial saved selections. Use combined category names and counts in selected summaries. Hide Soul Crystals from the picker and exclude them from Select all. Preserve existing rule scope, four marketboard-style groups, whole-group controls and wrapped icon rows. No automation or protection policy changes.
