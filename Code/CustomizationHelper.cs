using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Enums;
using SPTarkov.Server.Core.Models.Enums.Hideout;

namespace LacyPvETweaks;

public static class CustomizationHelper
{
    public static void SetQuest(
        IEnumerable<HideoutCustomisationGlobal> items,
        string questId,
        string localeText,
        Dictionary<MongoId, string> localeOverrides)
    {
        foreach (var customization in items)
        {
            if (customization.Conditions == null || customization.Conditions.Count == 0)
            {
                continue;
            }

            var condition = customization.Conditions[0];
            condition.ConditionType = "Quest";
            condition.AvailableAfter = 0;
            condition.Dispersion = 0;
            condition.GlobalQuestCounterId = "";
            condition.Target = new(null, questId);
            condition.Status = [QuestStatusEnum.Success];
            localeOverrides[condition.Id] = localeText;
        }
    }

    public static void SetLevel(
        IEnumerable<HideoutCustomisationGlobal> items,
        int level,
        Dictionary<MongoId, string> localeOverrides)
    {
        var localeText = $"Reach level {level} on your PMC character";
        foreach (var customization in items)
        {
            if (customization.Conditions == null || customization.Conditions.Count == 0)
            {
                continue;
            }

            var condition = customization.Conditions[0];
            condition.ConditionType = "Level";
            condition.AvailableAfter = 0;
            condition.Dispersion = 0;
            condition.GlobalQuestCounterId = "";
            condition.Value = level;
            condition.CompareMethod = ">=";
            localeOverrides[condition.Id] = localeText;
        }
    }

    public static void SetHideoutArea(
        IEnumerable<HideoutCustomisationGlobal> items,
        HideoutAreas areaType,
        int level,
        string areaName,
        Dictionary<MongoId, string> localeOverrides)
    {
        var localeText = $"Construct {areaName} level {level}";
        foreach (var customization in items)
        {
            if (customization.Conditions == null || customization.Conditions.Count == 0)
            {
                continue;
            }

            var condition = customization.Conditions[0];
            condition.ConditionType = "HideoutArea";
            condition.AvailableAfter = 0;
            condition.Dispersion = 0;
            condition.GlobalQuestCounterId = "";
            condition.AreaType = areaType;
            condition.Value = level;
            condition.CompareMethod = ">=";
            localeOverrides[condition.Id] = localeText;
        }
    }
}