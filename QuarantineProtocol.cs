using System;

namespace QuarantineProtocol
{
    public sealed class ModEntry : IMod
    {
        private const string ModId = "quarantine_protocol";
        private const string TriageHubId = "quarantine_protocol.triage_hub";
        private const string MedicalVendorClientId = "quarantine_protocol.daytime_medical_vendor";
        private const string MedicalVendorEventId = "quarantine_protocol.medical_vendor_arrives";
        private const string VendorQueuedCounter = "daytime_vendor_queued";
        private const string VendorStockedCounter = "daytime_vendor_stocked";
        private const string VendorStockCounterPrefix = "daytime_vendor_item_";
        private const string CareerId = "quarantine_protocol.field_medic";
        private ModLog log;
        private bool careerContentEnabled;

        private sealed class ItemSpec
        {
            public readonly string Id;
            public readonly string Name;
            public readonly string Description;
            public readonly int UnitValue;
            public readonly float MedicalWeight;
            public readonly float ScavengingWeight;

            public ItemSpec(string id, string name, string description, int unitValue,
                float medicalWeight, float scavengingWeight)
            {
                Id = id;
                Name = name;
                Description = description;
                UnitValue = unitValue;
                MedicalWeight = medicalWeight;
                ScavengingWeight = scavengingWeight;
            }
        }

        private static readonly ItemSpec[] ItemSpecs =
        {
            new ItemSpec("respirator", "过滤口罩", "可更换滤芯的轻型呼吸防护用品。", 18, 18, 18),
            new ItemSpec("screening_kit", "快速筛查盒", "一次性筛查耗材；批次标签有时会被重新贴过。", 22, 12, 12),
            new ItemSpec("vaccine_cooler", "疫苗冷链箱", "带温度记录器的密封药箱，断电或失温会影响估价。", 90, 3, 3),
            new ItemSpec("antiseptic", "舱内消毒剂", "用于高频接触表面的清洁剂。", 12, 15, 15),
            new ItemSpec("medical_pack", "基础医疗包", "整理过的站内常用医疗耗材。", 40, 8, 8),
            new ItemSpec("air_filter", "诊所空气滤芯", "适配小型循环风机的替换滤芯。", 55, 10, 10)
        };

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            ModHook.OnModItemDirectoryInit += RegisterItems;
            ModHook.OnNewGameStarted += OnNewGameStarted;
            ModHook.OnGameLoadedInit += OnGameLoaded;
            ModHook.OnAfterhourEventStarted += OnAfterhourEventStarted;
            ModHook.OnGenerateCustomerVeryEarly += OnGenerateCustomerVeryEarly;

            // Event schedules and locations must exist before a run reaches its
            // day-start scheduler. Their availability is gated by the scenario.
            RegisterTriageHub();
            RegisterSupplyEvents();

            ModHelper.AddStartingScenario(ModId, CareerId,
                title: () => "赤脚医生",
                description: () => "你曾在空间站底层诊所做志愿医护。疫情爆发后，隔离舱和诊所都缺人手。你带着基础医疗物资开了一家当铺，打算一边做生意，一边帮邻居渡过短缺期。",
                startWith: new Func<string>[]
                {
                    () => "一只基础医疗包、两只过滤口罩和一盒快速筛查耗材。",
                    () => "医疗短缺事件和隔离医疗点只在这个职业开局中启用。"
                },
                onStart: StartAsFieldMedic,
                iconKey: ModId + ":medical_pack",
                tag: () => "医疗短缺剧情",
                tagTone: StartingScenario.TagTone.Warning);

            log.Log("Field Medic starting scenario registered.");
        }

        public void OnDisable()
        {
            ModHook.OnModItemDirectoryInit -= RegisterItems;
            ModHook.OnNewGameStarted -= OnNewGameStarted;
            ModHook.OnGameLoadedInit -= OnGameLoaded;
            ModHook.OnAfterhourEventStarted -= OnAfterhourEventStarted;
            ModHook.OnGenerateCustomerVeryEarly -= OnGenerateCustomerVeryEarly;
            ModHelper.RemoveStartingScenarios(ModId);
            DisableCareerContent();
            ModHelper.RemoveAfterhourLocations(ModId);
            ModHelper.RemoveAfterhourEvents(ModId);
        }

        private void StartAsFieldMedic()
        {
            ModHelper.MoveItemToInventory(ModHelper.SpawnItem(ModId + ".medical_pack"));
            ModHelper.MoveItemToInventory(ModHelper.SpawnItem(ModId + ".respirator"));
            ModHelper.MoveItemToInventory(ModHelper.SpawnItem(ModId + ".respirator"));
            ModHelper.MoveItemToInventory(ModHelper.SpawnItem(ModId + ".screening_kit"));
            EnableCareerContent();
        }

        private void OnNewGameStarted(string scenarioId)
        {
            if (scenarioId == CareerId)
                EnableCareerContent();
            else
                DisableCareerContent();
        }

        private void OnGameLoaded()
        {
            if (ModHelper.IsStartingScenario(CareerId))
            {
                EnableCareerContent();
                EnsureVendorEventForLoadedTuesday();
                QueueDaytimeVendor();
            }
            else
                DisableCareerContent();
        }

        private void EnsureVendorEventForLoadedTuesday()
        {
            if (ModHelper.IsAfterhourEventActive(MedicalVendorEventId))
                return;

            StoreStation station = StoreStation.Instance;
            if (station == null || station.dayCounter % PlayerStore.DAY_IN_WEEK != (int)AfterhourWeekday.Tuesday)
                return;

            if (ModHelper.StartAfterhourEvent(MedicalVendorEventId, 1))
                log.Log("Loaded a Field Medic save on Tuesday; started the scheduled vendor event for today.");
        }

        private void EnableCareerContent()
        {
            if (careerContentEnabled)
                return;

            // Items are registered for every run so the starting-scenario API can
            // create its equipment. They enter loot only for the Field Medic run.
            foreach (ItemSpec item in ItemSpecs)
            {
                string itemId = ModId + "." + item.Id;
                ModHelper.AddLootEntry(ModId, "medicalTable", itemId, item.MedicalWeight);
                ModHelper.AddLootEntry(ModId, "dumpingGroundMedical", itemId, item.ScavengingWeight);
            }

            careerContentEnabled = true;
            log.Log("Field Medic career active: medical loot enabled; after-hours content is available for this scenario.");
        }

        private void DisableCareerContent()
        {
            if (!careerContentEnabled)
                return;

            foreach (ItemSpec item in ItemSpecs)
            {
                string itemId = ModId + "." + item.Id;
                ModHelper.RemoveLootEntry(ModId, "medicalTable", itemId);
                ModHelper.RemoveLootEntry(ModId, "dumpingGroundMedical", itemId);
            }

            careerContentEnabled = false;
            log.Log("Field Medic career inactive: career-only content removed.");
        }

        private static void RegisterItems(ModItemDirectory dir)
        {
            foreach (ItemSpec spec in ItemSpecs)
                AddItem(dir, spec);
        }

        private static void AddItem(ModItemDirectory dir, ItemSpec spec)
        {
            string itemId = ModId + "." + spec.Id;
            dir.Add(itemId, () =>
            {
                GameItem item = ItemDirectory.CreateEmptyItem(itemId);
                item.name = spec.Name;
                item.shortDescription = spec.Description;
                item.unitValue = spec.UnitValue;
                item.SetGameItemType(TypeHelper.MEDICAL);
                item.SetSpriteAndShapeFromMod(ModId, spec.Id);
                return item;
            });
        }

        private static void RegisterTriageHub()
        {
            ModHelper.AddAfterhourLocation(ModId, TriageHubId,
                title: () => "隔离医疗点",
                imageKey: ModId + ":quarantine_hub_card",
                isDiscovered: () => ModHelper.IsStartingScenario(CareerId),
                onArrive: () => { },
                buildPanel: builder =>
                {
                    builder.AddLabel("【隔离医疗点｜临时广播】\n补给船延迟，检疫舱实行分流。林医生、冷链货运员饶师傅和隔离舱家属米拉在这里等候。\n");
                    builder.AddLabel("【林医生】\n林医生：筛查盒和空气滤芯都见底了。我已经把需求报给地面，可回信要等下一次通信窗口。\n店主：当铺里只有几盒筛查耗材，还有一个冷链箱。\n林医生：先把封签和温度记录给我看。标签写着“疫苗”，不等于里面的药还能用。\n店主：你不担心筛查盒来源不明？\n林医生：担心。所以我需要你帮忙验货，不是让我盲目收货。\n");
                    builder.AddLabel("【饶师傅】\n饶师傅：别急着给我贴走私犯的标签。我负责把货送到舱门，舱门里面怎么换的封条，我看不见。\n店主：冷链记录上有一段温度跳变。\n饶师傅：那十七分钟是备用电源切换的时候。我把记录留着，就是不想让一整箱货被一句“坏了”算成废品。\n店主：但封签确实被动过。\n饶师傅：我只能证明箱子什么时候失温，不能证明谁动了封签。你要查，就从交接单查起。\n");
                    builder.AddLabel("【米拉】\n米拉：我想换一盒儿童退热药。家里能拿来当的，只有这只旧药箱。\n店主：箱子里是空的，值不了多少。\n米拉：它以前装着我弟弟的东西。现在我只想让他今晚睡得着。\n店主：我可以先收下口罩和消毒剂，药箱你带回去。\n米拉：谢谢。等隔离结束，我会把欠你的钱送来。\n");
                    builder.AddLabel("【公告】\n补给船延迟期间先核对封签和温度记录。失温药品不能按完整冷链货估价；诊所优先接收未拆封的筛查耗材和空气滤芯。");
                });
        }

        private void OnGenerateCustomerVeryEarly(StoreClientManager manager)
        {
            QueueDaytimeVendor(manager);
        }

        private void QueueDaytimeVendor(StoreClientManager manager = null)
        {
            if (!ModHelper.IsStartingScenario(CareerId) || !ModHelper.IsAfterhourEventActive(MedicalVendorEventId))
                return;

            if (ModHelper.GetAfterhourCounter(TriageHubId, VendorQueuedCounter, 0) > 0)
                return;

            if (manager == null)
            {
                if (PlayerStore.Instance == null)
                    return;
                manager = PlayerStore.Instance.storeClientManager;
            }

            if (manager == null)
                return;

            StoreClient vendor = StoreClientList.CreateSupplier();
            vendor.identifier = MedicalVendorClientId;
            vendor.displayName = "封控医疗品商人";
            vendor.realName = vendor.displayName;
            vendor.spriteName = SpriteDict.GetRandomMerchantSpriteName();
            vendor.isOfferWholesale = false;
            vendor.wholesaleDiscount = 0;

            Dialogue greeting = new Dialogue();
            greeting.SetText(vendor.displayName,
                "封控舱今天放行了这批医疗货物。我把六种物品各一件摆上柜台，按登记原价出售，不做批发折扣。请看货。\n");
            greeting.SetEndAction(StockFixedMedicalItems);
            vendor.mainDialogue = greeting;

            ModHelper.SetClientSource(vendor, ModId);
            manager.AddNextClient(vendor);
            ModHelper.SetAfterhourCounter(TriageHubId, VendorQueuedCounter, 1);
            log.Log("Queued the quarantine medical vendor at the daytime counter.");
        }

        private void StockFixedMedicalItems()
        {
            if (!ModHelper.IsStartingScenario(CareerId) || !ModHelper.IsAfterhourEventActive(MedicalVendorEventId))
                return;

            if (ModHelper.GetAfterhourCounter(TriageHubId, VendorStockedCounter, 0) > 0)
                return;

            int stocked = 0;
            foreach (ItemSpec item in ItemSpecs)
            {
                string itemCounter = VendorStockCounterPrefix + item.Id;
                if (ModHelper.GetAfterhourCounter(TriageHubId, itemCounter, 0) > 0)
                {
                    stocked++;
                    continue;
                }

                bool placed = PlayerStore.Instance.TryAddDirectSellingItemToTable(ModId + "." + item.Id);
                if (placed)
                {
                    ModHelper.SetAfterhourCounter(TriageHubId, itemCounter, 1);
                    stocked++;
                }
                else
                {
                    log.Warning("Could not place daytime vendor stock: " + item.Id + ".");
                }
            }

            if (stocked == ItemSpecs.Length)
            {
                ModHelper.SetAfterhourCounter(TriageHubId, VendorStockedCounter, 1);
                log.Log("Placed one of each medical item on the daytime sale counter at full item value.");
            }
        }

        private void OnAfterhourEventStarted(string locationId, string eventId)
        {
            if (eventId != MedicalVendorEventId)
                return;

            ModHelper.SetAfterhourCounter(TriageHubId, VendorQueuedCounter, 0);
            ModHelper.SetAfterhourCounter(TriageHubId, VendorStockedCounter, 0);
            foreach (ItemSpec item in ItemSpecs)
                ModHelper.SetAfterhourCounter(TriageHubId, VendorStockCounterPrefix + item.Id, 0);
            log.Log("Medical vendor event started; the daytime counter vendor is scheduled.");
        }

        private static void RegisterSupplyEvents()
        {
            ModHelper.AddAfterhourEvent(ModId, MedicalVendorEventId, AfterhourLocation.COMMISSARY,
                title: () => "封控医疗品商人抵站",
                durationDays: 1,
                description: () => "开局第 2 天（周二）起，每周二都有一位封控医疗品商人抵达。六件医疗物品各带一件，按基础估值原价出售。",
                effects: new AfterhourEffect[0],
                weekdays: new[] { AfterhourWeekday.Tuesday },
                canStart: () => ModHelper.IsStartingScenario(CareerId));

            ModHelper.AddAfterhourEvent(ModId, ModId + ".cargo_quarantine", AfterhourLocation.COMMISSARY,
                title: () => "医疗舱段临时封存",
                durationDays: 2,
                description: () => "检疫组扣留一批来源待核实的货物，空间站商店补货量下降。",
                effects: new[]
                {
                    ModHelper.AfterhourEffect(() => "空间站商店补货减少 35%", "commissary_restock_percent_of_max", -35f, AfterhourEffectPolarity.Bad)
                },
                dailyChancePercent: 25f,
                canStart: () => ModHelper.IsStartingScenario(CareerId));

            ModHelper.AddAfterhourEvent(ModId, ModId + ".cold_chain_failure", AfterhourLocation.COMMISSARY,
                title: () => "冷链电源故障",
                durationDays: 1,
                description: () => "冷藏舱备用电源切换失败，药品与食品补给暂缓入库。",
                effects: new[]
                {
                    ModHelper.AfterhourEffect(() => "空间站商店补货减少 60%", "commissary_restock_percent_of_max", -60f, AfterhourEffectPolarity.Bad)
                },
                dailyChancePercent: 15f,
                canStart: () => ModHelper.IsStartingScenario(CareerId));

            ModHelper.AddAfterhourEvent(ModId, ModId + ".relief_cargo", AfterhourLocation.COMMISSARY,
                title: () => "紧急医疗补给抵达",
                durationDays: 2,
                description: () => "一艘小型货船送来防护用品和常用耗材，商店开始补充库存。",
                effects: new[]
                {
                    ModHelper.AfterhourEffect(() => "空间站商店补货增加 50%", "commissary_restock_percent_of_max", 50f, AfterhourEffectPolarity.Good)
                },
                dailyChancePercent: 25f,
                canStart: () => ModHelper.IsStartingScenario(CareerId));
        }
    }
}
