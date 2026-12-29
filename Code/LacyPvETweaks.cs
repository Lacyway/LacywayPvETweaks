using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Enums.Hideout;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Mod;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace LacyPvETweaks;

public sealed record ModData : IModMetadata
{
    public string ModGuid { get; init; } = "com.lacyway.lpt";
    public string Name { get; init; } = "Lacyway's PvE Tweaks";
    public string Author { get; init; } = "Lacyway";
    public List<string> Contributors { get; init; } = ["Lacyway"];
    public SemanticVersioning.Version Version { get; init; } = new("1.4.3");
    public SemanticVersioning.Range SptVersion { get; init; } = new(">=5.0.0");
    public bool HasPrepatcher { get; init; }
    public List<string> Incompatibilities { get; init; }
    public Dictionary<string, SemanticVersioning.Range> ModDependencies { get; init; }
    public string Url { get; init; } = "https://github.com/Lacyway/LacywayPvETweaks";
    public string License { get; init; } = "ARR";
}

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public sealed class LacyPvETweaks(ISptLogger<LacyPvETweaks> logger, JsonUtil jsonUtil, TemplateTable templateTable,
    HideoutTable hideoutTable, LocaleTable localeTable, LocationTable locationTable, HideoutConfig hideoutConfig, ModHelper modHelper,
    IReadOnlyList<SptMod> sptMods) : IOnLoad
{
    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        string path;
        string configPath;
        TweaksConfig config;

        try
        {
            path = modHelper.GetAbsolutePathToModFolder(Assembly.GetExecutingAssembly());
            configPath = Path.Combine(path, "config", "config.jsonc");
            config = jsonUtil.DeserializeFromFile<TweaksConfig>(configPath);
        }
        catch (Exception ex)
        {
            logger.Error("Exception caught when loading config, mod won't be loaded", ex);
            return Task.CompletedTask;
        }

        if (config == null)
        {
            logger.Error("Config was invalid after loading, mod won't be loaded");
            return Task.CompletedTask;
        }

        var friendlyRefLoaded = sptMods
            .Any(m => m.ModMetadata.ModGuid == "com.acidphantasm.reffriendlyquests");

        if (config.RefChanges)
        {
            if (!friendlyRefLoaded)
            {
                logger.Debug("Changing ref");
                EditRef();
            }
            else
            {
                logger.Warning("[Lacyway's PvE Tweaks] You are attempting to modify Ref quests while having Ref Friendly Quests by AcidPhantasm loaded, disabling option...");
                config.RefChanges = false;
            }
        }

        if (config.RemoveTransitQuests)
        {
            logger.Debug("Changing transits");
            EditTransits();
        }

        if (config.RemoveRecipes)
        {
            logger.Debug("Changing recipes");
            EditRecipes();
        }

        if (config.EnableLabyrinth)
        {
            logger.Debug("Changing labyrinth");
            EditLabyrinth();
        }

        if (config.QuestTweaks)
        {
            logger.Debug("Changing quests");
            EditQuests();
        }

        if (config.AddRecipes)
        {
            logger.Debug("Adding new recipes");
            AddProductions();
        }

        if (config.RemoveMapLimitations)
        {
            logger.Debug("Removing map limitations");
            RemoveMapLimitations();
        }

        if (config.TweakExtracts)
        {
            logger.Debug("Tweaking extracts");
            TweakExtracts();
        }

        if (config.HideoutCustomizations)
        {
            logger.Debug("Adding unlockable customizations");
            UnlockableCustomizations();
        }

        if (config.TweakASVal)
        {
            logger.Debug("Tweaking the AS VAL");
            TweakASVal();
        }

        logger.Success("[Lacyway's PvE Tweaks] Successfully loaded!" +
            $"\nRef: {config.RefChanges}, Transits: {config.RemoveTransitQuests}, Recipes: {config.RemoveRecipes}," +
            $" Labyrinth: {config.EnableLabyrinth}, QuestsTweaks: {config.QuestTweaks}, AddRecipes: {config.AddRecipes}," +
            $" Remove Map Limits: {config.RemoveMapLimitations}, TweakExtracts: {config.TweakExtracts}, HideoutCustomizations: {config.HideoutCustomizations}," +
            $" TweakASVal: {config.TweakASVal}");

        return Task.CompletedTask;
    }

    /// <summary>
    /// Tweaks the AS VAL to not be a volcano
    /// </summary>
    /// <remarks>Based on the values of the old mod 'Make Val VSS great again'</remarks>
    private void TweakASVal()
    {
        var items = templateTable.Items;

        const float heatByShot = 1.4f;
        const float gunFactor = 0.98f;
        const float heatSp5 = 1.273f;
        const float heatSpt6 = 1.34f;
        const float heatPub9 = 1.3f;
        const float heatSpp = 1.206f;

        var vss = new MongoId("57838ad32459774a17445cd2");
        var val = new MongoId("57c44b372459772d2b39b8ce");

        var sp5 = new MongoId("57a0dfb82459774d3078b56c");
        var sp6 = new MongoId("57a0e5022459774d1673f889");
        var pub9 = new MongoId("61962d879bb3d20b0946d385");
        var spp = new MongoId("5c0d668f86f7747ccb7f13b2");

        if (items.TryGetValue(vss, out var vssTemplate))
        {
            vssTemplate.Properties.HeatFactorByShot = heatByShot;
            vssTemplate.Properties.HeatFactorGun = gunFactor;
        }
        else
        {
            logger.Error("Unable to find VSS template");
        }

        if (items.TryGetValue(val, out var valTemplate))
        {
            valTemplate.Properties.HeatFactorByShot = heatByShot;
            valTemplate.Properties.HeatFactorGun = gunFactor;
        }
        else
        {
            logger.Error("Unable to find VAL template");
        }

        if (items.TryGetValue(sp5, out var sp5Template))
        {
            sp5Template.Properties.HeatFactor = heatSp5;
        }
        else
        {
            logger.Error("Unable to find SP-5 template");
        }

        if (items.TryGetValue(sp6, out var sp6Template))
        {
            sp6Template.Properties.HeatFactor = heatSpt6;
        }
        else
        {
            logger.Error("Unable to find SP-6 template");
        }

        if (items.TryGetValue(pub9, out var pub9Template))
        {
            pub9Template.Properties.HeatFactor = heatPub9;
        }
        else
        {
            logger.Error("Unable to find PUB-9 template");
        }

        if (items.TryGetValue(spp, out var sppTemplate))
        {
            sppTemplate.Properties.HeatFactor = heatSpp;
        }
        else
        {
            logger.Error("Unable to find SPP template");
        }
    }

    /// <summary>
    /// Allows the player to unlock otherwise not unlockable customizations for the hideout
    /// </summary>
    private void UnlockableCustomizations()
    {
        var customizations = hideoutTable.Customisation.Globals;
        var globals = localeTable.Global;

        if (customizations == null)
        {
            return;
        }

        Dictionary<MongoId, string> localeOverrides = new();

        // Existing special event sets
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName.EndsWith("_Labyrinth")),
            "67a097379f2068e74603c6ac",
            "Complete the task Indisputable Authority",
            localeOverrides);
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_Kindergarten")),
            50,
            localeOverrides);

        // Season 1 Kord Breach (Battle Pass / League)
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName is "Ceiling_blackdivision" or "Floor_blackdivision" or "Wall_blackdivision_black" or "Target_BlackDivision"),
            "5c0d4e61d09282029f53920e",
            "Complete the task The Guide",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName is "Wall_blackdivision_red" or "Target_Wedge"),
            "5c51aac186f77432ea65c552",
            "Complete the task Collector",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName == "Target_Scorpion"),
            "59ca29fb86f77445ab465c87",
            "Complete the task The Punisher - Part 5",
            localeOverrides);

        // Special event sets & boss targets
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_Concrete")),
            25,
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName == "Target_Killa"),
            "5d25e2e286f77444001e2e48",
            "Complete the task The Huntsman Path - Sellout",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName == "Target_Tagilla"),
            "60c0c018f7afb4354815096a",
            "Complete the task The Huntsman Path - Factory Chief",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName == "Target_Knight"),
            "626bdcc3a371ee3a7a3514c5",
            "Complete the task Stray Dogs",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName == "Target_Zryachiy"),
            "625d6ff5ddc94657c21a1625",
            "Complete the task Network Provider - Part 1",
            localeOverrides);
        CustomizationHelper.SetHideoutArea(
            customizations.Where(c => c.SystemName == "Target_Kryakov"),
            HideoutAreas.ShootingRange,
            3,
            "Shooting Range",
            localeOverrides);

        // In-game store sets
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_MilitaryUS")),
            20,
            localeOverrides);
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_Asia")),
            30,
            localeOverrides);
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_Rave")),
            35,
            localeOverrides);

        // Pre-release & referral sets
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_EchoOfBattle")),
            20,
            localeOverrides);
        CustomizationHelper.SetLevel(
            customizations.Where(c => c.SystemName.EndsWith("_Forgotten")),
            25,
            localeOverrides);
        CustomizationHelper.SetHideoutArea(
            customizations.Where(c => c.SystemName is "TargetAceOfSpades" or "TargetAxeman"),
            HideoutAreas.ShootingRange,
            2,
            "Shooting Range",
            localeOverrides);
        CustomizationHelper.SetQuest(
            customizations.Where(c => c.SystemName.EndsWith("_Referral")),
            "5a27d2af86f7744e1115b323",
            "Complete the task Friend From the West - Part 2",
            localeOverrides);

        foreach ((var locale, var lazyLoadedValue) in globals)
        {
            lazyLoadedValue.AddTransformer(localeData =>
            {
                if (localeData is null)
                {
                    return localeData;
                }

                foreach (var (conditionId, text) in localeOverrides)
                {
                    localeData[conditionId] = text;
                }

                return localeData;
            });
        }
    }

    /// <summary>
    /// Tweaks some extracts to be less restrictive
    /// </summary>
    private void TweakExtracts()
    {
        var location = locationTable.Labyrinth;
        var extract = location?.Base.Exits
            .SingleOrDefault(e => e.Name == "labir_exit");
        if (extract != null)
        {
            logger.Debug("Found exfil");
            extract.MinTime = 300d;
            extract.MinTimePVE = 300d;
            extract.MaxTime = 0d;
            extract.MaxTimePVE = 0d;
            extract.ExfiltrationType = ExfiltrationType.Individual;
            return;
        }

        logger.Error("Could not find the Labyrinth extract. Did you modify your files?");
    }

    /// <summary>
    /// Removes map limitations from some quests
    /// </summary>
    private void RemoveMapLimitations()
    {
        var quests = templateTable.Quests;
        var globals = localeTable.Global;

        MongoId[] questsToClean =
        [
            new("59ca2eb686f77445a80ed049"), // punisher pt. 6
            new("5c0bd01e86f7747cdd799e56"), // insomnia
            new("5d25bfd086f77442734d3007"), // surv path - zhivchik
            new("5d25e29d86f7740a22516326")  // surv path - eagle-owl
        ];

        List<QuestCondition> toClean = [];
        Dictionary<MongoId, Quest> questsMap = [];
        foreach (var questId in questsToClean)
        {
            if (!quests.TryGetValue(questId, out var quest) || quest is null)
            {
                logger.Debug($"Quest {questId} not found in templateTable.Quests");
                continue;
            }

            var matching = quest.Conditions?.AvailableForFinish?
                .Where(c => c.Counter?.Conditions?.Any(qc => qc.ConditionType == "Location") == true)
                .ToList();

            if (matching != null && matching.Count > 0)
            {
                toClean.AddRange(matching);
                questsMap[questId] = quest;
            }
        }

        var removed = 0;
        foreach (var questCondition in toClean)
        {
            var result = questCondition.Counter?.Conditions?
                .RemoveAll(c => c.ConditionType == "Location");

            if (result is > 0)
            {
                removed += result.Value;
            }
        }

        var localeIdsToClean = toClean
            .Select(c => c.Id)
            .Distinct()
            .ToArray();

        logger.Debug($"Removed {removed} conditions, cleaning {localeIdsToClean.Length} locales");

        if (localeIdsToClean.Length == 0)
        {
            return;
        }

        // Explicit overrides for quests whose text no longer uses " (...)"
        Dictionary<MongoId, string> explicitOverrides = new()
        {
            [new("59ca2fba86f77445e4732b25")] = "Eliminate PMC operatives with the specified weapons",
            [new("5c1242fa86f7742aa04fed52")] = "Eliminate any target during 21:00-06:00"
        };

        // Update per-quest Localization dictionaries
        foreach (var quest in questsMap.Values)
        {
            if (quest.Localization is null)
            {
                continue;
            }

            foreach (var locDict in quest.Localization.Values)
            {
                if (locDict is null)
                {
                    continue;
                }

                foreach (var localeKey in localeIdsToClean)
                {
                    if (explicitOverrides.TryGetValue(localeKey, out var overrideText))
                    {
                        locDict[localeKey] = overrideText;
                        continue;
                    }

                    if (!locDict.TryGetValue(localeKey, out var entry) || entry is null)
                    {
                        continue;
                    }

                    var index = entry.LastIndexOf(" (", StringComparison.Ordinal);
                    if (index > -1)
                    {
                        locDict[localeKey] = entry[..index];
                    }
                }
            }
        }

        // Keep Global locale transformer in sync
        foreach (var (_, lazyLoadedValue) in globals)
        {
            lazyLoadedValue.AddTransformer(localeData =>
            {
                if (localeData is null)
                {
                    return localeData;
                }

                foreach (var localeKey in localeIdsToClean)
                {
                    if (explicitOverrides.TryGetValue(localeKey, out var overrideText))
                    {
                        localeData[localeKey] = overrideText;
                        continue;
                    }

                    if (!localeData.TryGetValue(localeKey, out var entry) || entry is null)
                    {
                        continue;
                    }

                    var index = entry.LastIndexOf(" (", StringComparison.Ordinal);
                    if (index > -1)
                    {
                        localeData[localeKey] = entry[..index];
                    }
                }

                return localeData;
            });
        }
    }


    /// <summary>
    /// Adds some new production recipes to the hideout
    /// </summary>
    private void AddProductions()
    {
        var recipes = hideoutTable.Production.Recipes;
        recipes?.Add(new()
        {
            AreaType = HideoutAreas.IntelligenceCenter,
            Count = 1,
            EndProduct = new("679b9819a2f2dd4da9023512"),
            Id = new("68ff59b36e8d3b39f1b42378"),
            IsCodeProduction = false,
            IsEncoded = false,
            Locked = false,
            NeedFuelForAllProductionTime = false,
            ProductionLimitCount = 0,
            ProductionTime = 3600,
            Continuous = false,
            Requirements = [
                new Requirement() {
                    AreaType = 11,
                    RequiredLevel = 2,
                    Type = "Area"
                },
                new Requirement() {
                    TemplateId = new("5c94bbff86f7747ee735c08f"),
                    Count = 2,
                    Type = "Item"
                },
                new Requirement() {
                    TemplateId = new("5c12613b86f7743bbe2c3f76"),
                    Count = 2,
                    Type = "Item"
                },
                new Requirement() {
                    TemplateId = new("62a0a16d0b9d3c46de5b6e97"),
                    Type = "Item"
                },
                new Requirement() {
                    TemplateId = new("5c052fb986f7746b2101e909"),
                    Type = "Tool"
                }
            ]
        });
    }

    /// <summary>
    /// Edits some quests to be less grindy
    /// </summary>
    private void EditQuests()
    {
        var quests = templateTable.Quests;
        var testDrivePt3 = quests["64f5deac39e45b527a7c4232"];
        var testDrivePt3Cond = testDrivePt3.Conditions.AvailableForFinish?.FirstOrDefault();
        if (testDrivePt3Cond != null)
        {
            testDrivePt3Cond.Value = 5;
        }

        var testDrivePt4 = quests["6574e0dedc0d635f633a5805"];
        var testDrivePt4Cond = testDrivePt4.Conditions.AvailableForFinish?.FirstOrDefault();
        if (testDrivePt4Cond != null)
        {
            testDrivePt4Cond.Value = 10;
        }

        var testDrivePt5 = quests["669fa3a40c828825de06d6a1"];
        var testDrivePt5Cond = testDrivePt5.Conditions.AvailableForFinish?.FirstOrDefault();
        if (testDrivePt5Cond != null)
        {
            testDrivePt5Cond.Value = 25;
        }

        var hunter = quests["600302d73b897b11364cd161"];
        var hunterCond = hunter.Conditions.AvailableForFinish?.FirstOrDefault();
        if (hunterCond != null)
        {
            hunterCond.Value = 10;
        }

        var mallCop = quests["64e7b99017ab941a6f7bf9d7"];
        var mallCopCond = mallCop.Conditions.AvailableForFinish?.FirstOrDefault();
        if (mallCopCond != null)
        {
            mallCopCond.Value = 5;
        }

        var huntsmanPerimeter = quests["5d25e2b486f77409de05bba0"];
        var huntsmanPerimeterCond = huntsmanPerimeter.Conditions.AvailableForFinish?.FirstOrDefault();
        if (huntsmanPerimeterCond != null)
        {
            huntsmanPerimeterCond.Value = 3;
        }
    }

    /// <summary>
    /// Removes all transit requirements and converts them into normal quests
    /// </summary>
    private void EditTransits()
    {
        var quests = templateTable.Quests;
        var globals = localeTable.Global;

        var transitQuests = quests
            .Where(q => q.Value?.Conditions?.AvailableForFinish?
                .Any(cond => cond?.Counter?.Conditions?
                .Any(y => (y?.Status?.Count ?? 0) == 1 && y.Status.Contains("Transit")) == true) == true
            ).ToArray();

        var localesToClean = new List<MongoId>();

        logger.Debug($"Found {transitQuests.Length} quests");
        for (var i = 0; i < transitQuests.Length; i++)
        {
            (var questId, var quest) = transitQuests[i];
            var conditions = quest.Conditions?.AvailableForFinish?
                .Where(x => x.Counter?.Conditions?.Any(y => y.Status?.Count == 1 && y.Status.Contains("Transit")) == true)
                .ToList();

            if (conditions.Count == 0)
            {
                logger.Debug($"No transit conditions found in {questId}");
                continue;
            }

            for (var j = 0; j < quest.Conditions?.AvailableForFinish?.Count; j++)
            {
                var cond = quest.Conditions.AvailableForFinish[j];
                if (cond.OneSessionOnly.GetValueOrDefault())
                {
                    cond.OneSessionOnly = false;
                    localesToClean.Add(cond.Id);
                }
            }

            foreach (var condition in conditions)
            {
                logger.Debug("Found the condition");
                if (condition.OneSessionOnly.GetValueOrDefault())
                {
                    logger.Debug("Condition should be cleaned");
                    localesToClean.AddRange(quest.Conditions.AvailableForFinish.Select(x => x.Id));
                }
                quest.Conditions.AvailableForFinish.Remove(condition);
            }

            var childConditions = quest.Conditions?.AvailableForFinish?
                .Where(c => c.VisibilityConditions?.Count > 0)
                .ToList();

            var conditionIds = conditions
                .Select(c => c.Id)
                .ToHashSet();

            if (childConditions != null)
            {
                foreach (var childCondition in childConditions)
                {
                    var toRemove = childCondition.VisibilityConditions?
                        .Where(vc => conditionIds.Contains(vc.Target))
                        .ToList();

                    if (toRemove != null)
                    {
                        foreach (var removeCondition in toRemove)
                        {
                            logger.Debug($"Removing visibility condition {removeCondition?.Id}");
                            childCondition.VisibilityConditions?.Remove(removeCondition);
                        }
                    }
                }
            }
        }

        if (localesToClean.Count > 0)
        {
            var uniqueLocalesToClean = localesToClean.Distinct().ToArray();
            logger.Debug($"Cleaning up {uniqueLocalesToClean.Length} locales.");

            // Update per-quest Localization dictionaries
            foreach (var (_, quest) in transitQuests)
            {
                if (quest?.Localization is null)
                {
                    continue;
                }

                foreach (var locDict in quest.Localization.Values)
                {
                    if (locDict is null)
                    {
                        continue;
                    }

                    foreach (var localeKey in uniqueLocalesToClean)
                    {
                        if (!locDict.TryGetValue(localeKey, out var entry) || entry is null)
                        {
                            continue;
                        }

                        var index = entry.LastIndexOf(" (", StringComparison.Ordinal);
                        if (index > -1)
                        {
                            locDict[localeKey] = entry[..index];
                        }
                    }
                }
            }

            // Keep Global locale transformer in sync
            foreach (var (_, lazyLoadedValue) in globals)
            {
                lazyLoadedValue.AddTransformer(localeData =>
                {
                    if (localeData is null)
                    {
                        return localeData;
                    }

                    foreach (var localeKey in uniqueLocalesToClean)
                    {
                        if (!localeData.TryGetValue(localeKey, out var entry) || entry is null)
                        {
                            continue;
                        }

                        var index = entry.LastIndexOf(" (", StringComparison.Ordinal);
                        if (index > -1)
                        {
                            localeData[localeKey] = entry[..index];
                        }
                    }

                    return localeData;
                });
            }
        }
    }

    /// <summary>
    /// Enables Labyrinth on the map screen and moves the entry point
    /// </summary>
    private void EditLabyrinth()
    {
        var labyrinth = locationTable.Labyrinth;
        labyrinth.Base.Enabled = true;
        labyrinth.Base.IconY = 250f;
        labyrinth.Base.DisabledForScav = true;
        labyrinth.Base.ForceOnlineRaidInPVE = false;
    }

    /// <summary>
    /// Removes arena / event recipes
    /// </summary>
    private void EditRecipes()
    {
        var production = hideoutTable.Production;

        MongoId[] idsToRemove = [
            new("67c9d54b017035dd060bff5e"),
            new("6666d7ea0b734650a91d0a42"),
            new("6666d899eb78191c502350b2"),
            new("66575197464c4b4ba4671004"),
            new("67caf5c5bfe0242ab1032966"),
            new("6666d829a8298779fc40e537"),
            new("67c9d447b53b0fcf1d0bb0ab"),
            new("67c9d4b251ce173bff01eec7"),
            new("67c9d5035be7fc94c806dee9"),
            new("66582be04de4820934746cea"),

            // non-arena crates
            new("67449c79268737ef6908d636"),
            new("6745925da9c9adf0450d5bca")
        ];

        production.Recipes?
            .RemoveAll(x => idsToRemove.Contains(x.Id));

        var config = hideoutConfig;

        MongoId[] newCraftsToRemove = [
            new("67c5e55af344981d56050e7d"),
            new("67c5e56ef344981d56050e7e"),
            new("67c5eb0d533c65affb6732f7"),
            new("67c5eb17ec157da6c94dea6c"),
            new("67c5eb28a475f1532525477e"),
            new("67c5eb3036d41e7e85c62f06"),
            new("67cb4b25bb7852bce4a14364"),
            new("67cb4bb6dac4a5492d2e966a")
        ];

        config?.HideoutCraftsToAdd
            .RemoveAll(r => newCraftsToRemove.Contains(r.NewId));
        production.Recipes?
            .RemoveAll(x => newCraftsToRemove.Contains(x.Id));
    }

    /// <summary>
    /// Changes Ref quests to be PvE friendly
    /// </summary>
    private void EditRef()
    {
        MongoId[] refQuests = [
            new("68341eb25619c8e2a9031501"), // [0] To Great Heights! - Part 1 [PVE ZONE]
        new("68341f6fe2e7ef70a3060a0a"), // [1] To Great Heights! - Part 2 [PVE ZONE]
        new("6834202a186efa3c5b07f9a2"), // [2] To Great Heights! - Part 3 [PVE ZONE]
        new("683421515619c8e2a9031511"), // [3] To Great Heights! - Part 4 [PVE ZONE]
        new("68342265a8d674b5740b31f0"), // [4] To Great Heights! - Part 5 [PVE ZONE]
        new("68342446a8d674b5740b31fc"), // [5] Against the Conscience - Part 2 [PVE ZONE]
        new("69788d4e963f08d9140bce19"), // [6] Professional Fitness - Part 1 [PVE ZONE]
        new("6978907718bd6d7cbd0e8b8e"), // [7] Professional Fitness - Part 2 [PVE ZONE]
        new("697895277d31587eab080266"), // [8] To Great Heights! - Part 6 [PVE ZONE]
        new("69789660b2187365e70bb94a")  // [9] Hold the Lead [PVE ZONE]
        ];

        var quests = templateTable.Quests;
        var globals = localeTable.Global;

        // To Great Heights! - Part 1 (replaces winning 1 Arena match)
        var part1 = quests[refQuests[0]];
        part1.ArenaLocations?.Clear();
        part1.GameModes?.Clear();
        part1.Conditions.AvailableForFinish.Clear();
        part1.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("68341eb25619c8e2a9031504"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 20,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd84d"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("67ee87fa75a5d18861fe8f88"),
                    Target = new(null, "Savage"),
                    Value = 1
                }
                ]
            }
        });

        // To Great Heights! - Part 2 (replaces winning 1 TeamFight/BlastGang/CheckPoint match)
        var part2 = quests[refQuests[1]];
        part2.ArenaLocations?.Clear();
        part2.GameModes?.Clear();
        part2.Conditions.AvailableForFinish.Clear();
        part2.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("68341f6fe2e7ef70a3060a0d"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 20,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd84e"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("655e483da3ee7d4c56241e17"),
                    Target = new(null, "AnyPmc"),
                    Value = 1
                }
                ]
            }
        });

        // To Great Heights! - Part 3 (replaces winning 2 matches placing <=3 in team)
        var part3 = quests[refQuests[2]];
        part3.ArenaLocations?.Clear();
        part3.GameModes?.Clear();
        part3.Conditions.AvailableForFinish.Clear();
        part3.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("662bb201589b7f21d7ab98fa"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 10,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd84f"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("68ebbdf496bacde419279d25"),
                    Target = new(null, "Usec"),
                    Value = 1
                }
                ]
            }
        });
        part3.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("67ebc19b79b4cd1899cb20f7"),
            Index = 1,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 10,
            Counter = new()
            {
                Id = new("6b300756fa85627b47bdd84b"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("67ebc19b79b4cd1899cb20f8"), // distinct from outer condition ID
                    Target = new(null, "Bear"),
                    Value = 1
                }
                ]
            }
        });

        // To Great Heights! - Part 4 (replaces winning 3 Arena matches + fail on 4 losses)
        var part4 = quests[refQuests[3]];
        part4.ArenaLocations?.Clear();
        part4.GameModes?.Clear();
        part4.Conditions.Fail?.Clear(); // removes vanilla Arena loss fail condition (683421515619c8e2a903151b)
        part4.Conditions.AvailableForFinish.Clear();
        part4.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("683421515619c8e2a9031514"),
            Index = 0,
            ConditionType = "HandoverItem",
            DynamicLocale = false,
            VisibilityConditions = [],
            Value = 15,
            DogtagLevel = 40,
            OnlyFoundInRaid = true,
            MaxDurability = 100,
            MinDurability = 0,
            Target = new(
            [
                ItemTpl.BARTER_DOGTAG_BEAR, ItemTpl.BARTER_DOGTAG_BEAR_EOD, ItemTpl.BARTER_DOGTAG_BEAR_PRESTIGE_1,
            ItemTpl.BARTER_DOGTAG_BEAR_PRESTIGE_2, ItemTpl.BARTER_DOGTAG_BEAR_PRESTIGE_3, ItemTpl.BARTER_DOGTAG_BEAR_PRESTIGE_4,
            ItemTpl.BARTER_DOGTAG_BEAR_TUE
            ], null)
        });
        part4.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("683421515619c8e2a9031515"),
            Index = 1,
            ConditionType = "HandoverItem",
            DynamicLocale = false,
            VisibilityConditions = [],
            Value = 15,
            DogtagLevel = 40,
            OnlyFoundInRaid = true,
            MaxDurability = 100,
            MinDurability = 0,
            Target = new(
            [
                ItemTpl.BARTER_DOGTAG_USEC, ItemTpl.BARTER_DOGTAG_USEC_EOD, ItemTpl.BARTER_DOGTAG_USEC_PRESTIGE_1,
            ItemTpl.BARTER_DOGTAG_USEC_PRESTIGE_2, ItemTpl.BARTER_DOGTAG_USEC_PRESTIGE_3, ItemTpl.BARTER_DOGTAG_USEC_PRESTIGE_4,
            ItemTpl.BARTER_DOGTAG_USEC_TUE
            ], null)
        });

        // To Great Heights! - Part 5 (replaces winning 1 match placing <=2 in team)
        var part5 = quests[refQuests[4]];
        part5.ArenaLocations?.Clear();
        part5.GameModes?.Clear();
        part5.Conditions.AvailableForFinish.Clear();
        part5.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("662bb2c053b4c3d95e2e0753"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 1,
            OneSessionOnly = true,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd850"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("68ebc1df1075f80e50e79cdb"),
                    SavageRole = ["bossKnight"],
                    Target = new(null, "Savage"),
                    Value = 1,
                    ResetOnSessionEnd = true
                }
                ]
            }
        });
        part5.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("67e6b6e2727d4a1492fcfe1c"),
            Index = 1,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 1,
            OneSessionOnly = true,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd851"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("68ebc226ed17d544f9264fc8"),
                    SavageRole = ["followerBigPipe"],
                    Target = new(null, "Savage"),
                    Value = 1,
                    ResetOnSessionEnd = true
                }
                ]
            }
        });
        part5.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("68ebc2460d29c043fcbd49b9"),
            Index = 2,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 1,
            OneSessionOnly = true,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd852"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("68ebc2492a2f82eace148352"),
                    SavageRole = ["followerBirdEye"],
                    Target = new(null, "Savage"),
                    Value = 1,
                    ResetOnSessionEnd = true
                }
                ]
            }
        });

        // Against the Conscience - Part 2 (replaces 100 kills in Arena)
        var againstConscience2 = quests[refQuests[5]];
        againstConscience2.ArenaLocations?.Clear();
        againstConscience2.GameModes?.Clear();
        againstConscience2.Conditions.AvailableForFinish.Clear();
        againstConscience2.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("68342446a8d674b5740b3200"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 3,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd853"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("663b9bde92a93ce2d8b0b835"),
                    SavageRole = ["bossPartisan"],
                    Target = new(null, "Savage"),
                    Value = 1
                }
                ]
            }
        });

        // Professional Fitness - Part 1 (replaces ArenaGameMode CheckPoint/LastHero objective)
        var profFit1 = quests[refQuests[6]];
        profFit1.ArenaLocations?.Clear();
        profFit1.GameModes?.Clear();
        profFit1.Conditions.AvailableForFinish.Clear();
        profFit1.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("69788d4e963f08d9140bce1c"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 15,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd854"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("69788c7c03d90109c450897c"),
                    Target = new(null, "Savage"),
                    Value = 1
                }
                ]
            }
        });

        // Professional Fitness - Part 2 (already Kill 20 AnyPmc)
        var profFit2 = quests[refQuests[7]];
        profFit2.ArenaLocations?.Clear();

        // To Great Heights! - Part 6 (replaces winning 2 Arena matches)
        var part6 = quests[refQuests[8]];
        part6.ArenaLocations?.Clear();
        part6.GameModes?.Clear();
        part6.Conditions.AvailableForFinish.Clear();
        part6.Conditions.AvailableForFinish.Add(new QuestCondition()
        {
            Id = new("6978a2bc18130b67d9156d7a"),
            Index = 0,
            ConditionType = "CounterCreator",
            DynamicLocale = false,
            VisibilityConditions = [],
            Type = "Elimination",
            Value = 25,
            Counter = new()
            {
                Id = new("6b30076dfa85627b47bdd855"),
                Conditions =
                [
                    new()
                {
                    ConditionType = "Kills",
                    CompareMethod = ">=",
                    Distance = new()
                    {
                        CompareMethod = ">="
                    },
                    Id = new("6978a2cbad936697b20fd515"),
                    Target = new(null, "AnyPmc"),
                    Value = 1
                }
                ]
            }
        });

        // Hold the Lead (already Kill 75 AnyPmc)
        var holdTheLead = quests[refQuests[9]];
        holdTheLead.ArenaLocations?.Clear();

        // Shared locale overrides for both per-quest Localization and Global locales
        Dictionary<MongoId, Dictionary<string, string>> questLocales = new()
        {
            [refQuests[0]] = new() { ["68341eb25619c8e2a9031504"] = "Eliminate scavs on any location" },
            [refQuests[1]] = new() { ["68341f6fe2e7ef70a3060a0d"] = "Eliminate PMCs on any location" },
            [refQuests[2]] = new()
            {
                ["662bb201589b7f21d7ab98fa"] = "Eliminate USEC PMC operatives on any location",
                ["67ebc19b79b4cd1899cb20f7"] = "Eliminate BEAR PMC operatives on any location"
            },
            [refQuests[3]] = new()
            {
                ["683421515619c8e2a9031514"] = "Hand over the found in raid BEAR PMC dogtag (Level 40+)",
                ["683421515619c8e2a9031515"] = "Hand over the found in raid USEC PMC dogtag (Level 40+)"
            },
            [refQuests[4]] = new()
            {
                ["662bb2c053b4c3d95e2e0753"] = "Eliminate Knight in one raid",
                ["67e6b6e2727d4a1492fcfe1c"] = "Eliminate Big Pipe in one raid",
                ["68ebc2460d29c043fcbd49b9"] = "Eliminate Bird Eye in one raid"
            },
            [refQuests[5]] = new() { ["68342446a8d674b5740b3200"] = "Eliminate Partisan 3 times" },
            [refQuests[6]] = new() { ["69788d4e963f08d9140bce1c"] = "Eliminate scavs on any location" },
            [refQuests[7]] = new() { ["6978907718bd6d7cbd0e8b91"] = "Eliminate PMCs on any location" },
            [refQuests[8]] = new() { ["6978a2bc18130b67d9156d7a"] = "Eliminate PMCs on any location" },
            [refQuests[9]] = new() { ["69789660b2187365e70bb94d"] = "Eliminate PMCs on any location" }
        };

        // Update per-quest Localization dictionaries (used in SPT 5.0)
        foreach (var (questId, entries) in questLocales)
        {
            var quest = quests[questId];
            if (quest.Localization is null)
            {
                continue;
            }

            foreach (var locDict in quest.Localization.Values)
            {
                if (locDict is null)
                {
                    continue;
                }

                foreach (var (key, text) in entries)
                {
                    locDict[key] = text;
                }
            }
        }

        // Keep Global locale transformer in sync
        foreach ((var locale, var lazyLoadedValue) in globals)
        {
            lazyLoadedValue.AddTransformer(localeData =>
            {
                if (localeData is null)
                {
                    return localeData;
                }

                foreach (var entries in questLocales.Values)
                {
                    foreach (var (key, text) in entries)
                    {
                        localeData[key] = text;
                    }
                }

                return localeData;
            });
        }
    }
}
