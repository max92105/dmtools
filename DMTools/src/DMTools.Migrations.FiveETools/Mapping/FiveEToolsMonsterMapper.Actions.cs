using System.Globalization;
using System.Text.RegularExpressions;
using DMTools.Domain.Monsters;
using Newtonsoft.Json.Linq;

namespace DMTools.Migrations.FiveETools.Mapping;

/// <summary>Actions, bonus actions, reactions, legendary, mythic and lair actions of a monster.</summary>
public static partial class FiveEToolsMonsterMapper
{
    private enum ActionKind
    {
        Action,
        Bonus,
        Reaction,
        Legendary,
        Lair,
    }

    private static void MapActions(JObject monster, JObject? legendaryGroup, MappedMonster result)
    {
        AddActions(result, Entries(monster["action"]), ActionKind.Action);

        // Spellcasting shown as an action: the block of spells is its text.
        foreach (JObject spellcasting in Entries(monster["spellcasting"]).Where(spellcasting => (string?)spellcasting["displayAs"] == "action"))
        {
            string text = (string?)spellcasting["type"] is null or "spellcasting"
                ? FiveEToolsText.RenderSpellcasting(spellcasting)
                : FiveEToolsText.Render(spellcasting["entries"] ?? spellcasting["entry"]);
            AddAction(result, Name(spellcasting, "Action"), text, ActionKind.Action);
        }

        AddActions(result, Entries(monster["bonus"]), ActionKind.Bonus);
        AddActions(result, Entries(monster["reaction"]), ActionKind.Reaction);
        AddActions(result, Entries(monster["legendary"]), ActionKind.Legendary);
        AddActions(result, Entries(monster["mythic"]), ActionKind.Legendary, " (Mythic)");

        // Legendary actions per round (the stat block writes the intro sentence from it).
        if (Entries(monster["legendary"]).Any())
        {
            result.Monster.LegendaryActionCount = (int?)monster["legendaryActions"] ?? 3;
        }

        if (legendaryGroup?["lairActions"] is JArray lairActions)
        {
            result.Monster.LairActionsIntro = MapLairActions(lairActions, result);
        }

        // Multiattack is always the first action.
        List<MonsterAction> ordered = [.. result.Actions.OrderBy(action => action.Name.StartsWith("Multiattack", StringComparison.OrdinalIgnoreCase) ? 0 : 1)];
        result.Actions.Clear();
        result.Actions.AddRange(ordered);
        for (int index = 0; index < ordered.Count; index++)
        {
            ordered[index].SortOrder = index;
        }
    }

    private static void AddActions(MappedMonster result, IEnumerable<JObject> actions, ActionKind kind, string nameSuffix = "")
    {
        foreach (JObject action in actions)
        {
            string text = (string?)action["type"] == "spellcasting"
                ? FiveEToolsText.RenderSpellcasting(action)
                : FiveEToolsText.Render(action["entries"] ?? action["entry"]);
            AddAction(result, Name(action, "Action") + nameSuffix, text, kind);
        }
    }

    /// <summary>Each bullet of the lair actions is a lair action; the sentences around them are the intro, which this returns.</summary>
    private static string MapLairActions(JArray lairActions, MappedMonster result)
    {
        List<string> intro = [];
        int unnamed = 0;
        foreach (JToken part in lairActions)
        {
            if (part is not JObject list || (string?)list["type"] != "list")
            {
                intro.Add(FiveEToolsText.Render(part));
                continue;
            }

            foreach (JToken item in FiveEToolsText.ArrayOf(list["items"]))
            {
                if (item is JObject named && named["name"] != null)
                {
                    AddAction(result, FiveEToolsText.StripTags((string?)named["name"]).TrimEnd('.', ' '), FiveEToolsText.Render(named["entry"] ?? named["entries"]), ActionKind.Lair);
                }
                else
                {
                    unnamed++;
                    AddAction(result, "Lair Action " + unnamed.ToString(CultureInfo.InvariantCulture), FiveEToolsText.Render(item), ActionKind.Lair);
                }
            }
        }

        return string.Join("\n", intro.Where(sentence => sentence.Length > 0));
    }

    private static void AddAction(MappedMonster result, string name, string text, ActionKind kind)
    {
        var action = new MonsterAction
        {
            Id = Guid.NewGuid(),
            MonsterId = result.Monster.Id,
            Name = name,
            Description = text,
            IsBonus = kind == ActionKind.Bonus,
            IsReaction = kind == ActionKind.Reaction,
            IsLegendary = kind == ActionKind.Legendary,
            IsLair = kind == ActionKind.Lair,
        };
        FillAttackFields(action, text);
        result.Actions.Add(action);
    }

    /// <summary>Fills attack bonus, range and damage from the rendered description (used by the stat block tools).</summary>
    private static void FillAttackFields(MonsterAction action, string text)
    {
        string plain = text.Replace('−', '-').Replace('–', '-');
        Match attack = AttackRoll().Match(plain);
        if (attack.Success)
        {
            action.AttackBonus = FiveEToolsText.ParseInteger(attack.Groups[2].Value);
            action.OverrideAttackBonus = true;
            action.Range = AttackRange(attack.Groups[1].Value.ToLowerInvariant(), plain) ?? action.Range;
        }

        Match hit = HitDamage().Match(plain);
        if (hit.Success)
        {
            action.DamageDice = hit.Groups[1].Value;
            if (hit.Groups[3].Success)
            {
                action.DamageBonus = (hit.Groups[2].Value == "-" ? -1 : 1) * FiveEToolsText.ParseInteger(hit.Groups[3].Value);
            }

            action.DamageType = FiveEToolsText.AsInData(CanonicalDamageType(hit.Groups[4].Value));
        }
    }

    /// <summary>"Melee (5 ft.)", "Ranged (80/320 ft.)", "Melee or Ranged (5 ft. or 20/60 ft.)"; null when the text gives none.</summary>
    private static string? AttackRange(string kind, string text)
    {
        Match reach = Reach().Match(text);
        Match range = AttackRangeDistance().Match(text);
        return kind switch
        {
            "melee" when reach.Success => "Melee (" + reach.Groups[1].Value + ")",
            "ranged" when range.Success => "Ranged (" + range.Groups[1].Value + ")",
            "melee or ranged" when reach.Success && range.Success => "Melee or Ranged (" + reach.Groups[1].Value + " or " + range.Groups[1].Value + ")",
            _ => null,
        };
    }

    [GeneratedRegex(@"\b(Melee or Ranged|Melee|Ranged)\s+(?:Weapon\s+|Spell\s+)?Attack(?:\s+Roll)?:\s*([+-]?\d+)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AttackRoll();

    [GeneratedRegex(@"reach\s+(\d+\s*ft\.?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Reach();

    [GeneratedRegex(@"range\s+(\d+(?:/\d+)?\s*ft\.?)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AttackRangeDistance();

    [GeneratedRegex(@"Hit:\s*\d+\s*\((\d+d\d+)(?:\s*([+-])\s*(\d+))?\)\s+([A-Za-z]+)\s+damage", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex HitDamage();
}
