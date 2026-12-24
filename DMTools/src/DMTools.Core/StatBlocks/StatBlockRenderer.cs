using System.Text;
using DMTools.Domain.Monsters;

namespace DMTools.Core.StatBlocks;

/// <summary>
/// A monster's stat block as an HTML page in the style of the Monster Manual, on the app's dark background
/// (StatBlocks/StatBlockTemplate.html).
/// </summary>
public static class StatBlockRenderer
{
    private const int UsualLegendaryActions = 3;

    private const string HeadEnd = "</head>";

    private static readonly Lazy<string> Template = new(() => EmbeddedFiles.ReadText("StatBlocks/StatBlockTemplate.html"));

    // The template asks for Georgia: Gelasio is given under that name.
    private static readonly Lazy<string> TemplateWithEmbeddedFonts = new(() => Template.Value.Replace(
        HeadEnd, "<style>" + EmbeddedFonts.GelasioFontFaces("Georgia") + "</style>" + HeadEnd, StringComparison.Ordinal));

    /// <param name="statBlock">The monster to show.</param>
    /// <param name="fonts">The computer's Georgia, or Gelasio built into the page (the same on every system).</param>
    public static string Render(MonsterStatBlock statBlock, StatBlockFonts fonts = StatBlockFonts.System)
    {
        var context = new StatBlockContext(statBlock);
        var html = new StringBuilder(fonts == StatBlockFonts.Embedded ? TemplateWithEmbeddedFonts.Value : Template.Value);
        html.Append("<div class=\"stat-block\"><div class=\"bar\"></div><div class=\"content-wrap\">");
        AppendHeading(html, statBlock.Monster);
        AppendTopStats(html, context);
        AppendTraits(html, statBlock.Traits);
        AppendActions(html, context);
        AppendRegionalEffects(html, statBlock.Monster);
        html.Append("</div><div class=\"bar\"></div></div></body></html>");
        return html.ToString();
    }

    private static void AppendHeading(StringBuilder html, Monster monster)
    {
        string subtype = monster.Subtype.Length == 0 ? "" : " (" + StatBlockText.Encode(monster.Subtype) + ")";
        html.Append("<div class=\"creature-heading\">")
            .Append("<h1>").Append(StatBlockText.Encode(monster.Name)).Append("</h1>")
            .Append("<h2>").Append(StatBlockText.Encode(monster.Size + " " + monster.Type)).Append(subtype)
            .Append(", ").Append(StatBlockText.Encode(monster.Alignment)).Append("</h2>")
            .Append("</div>");
    }

    private static void AppendTopStats(StringBuilder html, StatBlockContext context)
    {
        MonsterStatBlock statBlock = context.StatBlock;
        Monster monster = statBlock.Monster;
        html.Append("<div class=\"top-stats\"><hr class=\"tapered-rule\" />");
        AppendLine(html, "Armor Class", StatBlockText.ArmorClasses(statBlock.ArmorClasses));
        AppendLine(html, "Hit Points", StatBlockText.Number(monster.HitPoints));
        AppendLine(html, "Speed", StatBlockText.Speeds(statBlock.Speeds));
        html.Append("<hr class=\"tapered-rule\" />");
        AppendAbilityTable(html, statBlock);
        html.Append("<hr class=\"tapered-rule\" />");
        AppendLineIfAny(html, "Saving Throws", StatBlockText.SavingThrows(statBlock.AbilityScores));
        AppendLineIfAny(html, "Skills", StatBlockText.Skills(statBlock.Skills));
        AppendLineIfAny(html, "Damage Vulnerabilities", StatBlockText.DamageModifiers(statBlock.DamageModifiers, DamageModifierTypes.Vulnerability));
        AppendLineIfAny(html, "Damage Resistances", StatBlockText.DamageModifiers(statBlock.DamageModifiers, DamageModifierTypes.Resistance));
        AppendLineIfAny(html, "Damage Immunities", StatBlockText.DamageModifiers(statBlock.DamageModifiers, DamageModifierTypes.Immunity));
        AppendLineIfAny(html, "Condition Immunities", StatBlockText.Encode(monster.ConditionImmunities));
        AppendLine(html, "Senses", StatBlockText.Senses(statBlock.Senses));
        AppendLine(html, "Languages", monster.Languages.Length == 0 ? StatBlockText.None : StatBlockText.Encode(monster.Languages));
        AppendLine(html, "Challenge", StatBlockText.ChallengeRating(monster.ChallengeRating) + " (proficiency +" + StatBlockText.Number(context.ProficiencyBonus) + ")");
        html.Append("</div>");
    }

    private static void AppendAbilityTable(StringBuilder html, MonsterStatBlock statBlock)
    {
        html.Append("<table class=\"abilities-table\"><tbody><tr>");
        foreach (Ability ability in Abilities.All)
        {
            html.Append("<th>").Append(ability.Abbreviation).Append("</th>");
        }

        html.Append("</tr><tr>");
        foreach (Ability ability in Abilities.All)
        {
            AbilityScore? score = statBlock.AbilityScores.FirstOrDefault(found => found.AbilityId == ability.Id);
            html.Append("<td>").Append(score is null ? "-" : StatBlockText.AbilityScore(score.Score)).Append("</td>");
        }

        html.Append("</tr></tbody></table>");
    }

    private static void AppendTraits(StringBuilder html, IEnumerable<MonsterTrait> traits)
    {
        foreach (MonsterTrait trait in traits)
        {
            AppendBlock(html, trait.Name, StatBlockText.Paragraphs(trait.Description));
        }
    }

    private static void AppendActions(StringBuilder html, StatBlockContext context)
    {
        IReadOnlyList<MonsterAction> actions = context.StatBlock.Actions;
        Monster monster = context.StatBlock.Monster;
        AppendActionSection(html, "Actions", actions.Where(action => !action.IsLegendary && !action.IsBonus && !action.IsReaction && !action.IsLair), context);
        AppendActionSection(html, "Bonus Actions", actions.Where(action => action.IsBonus), context);
        AppendActionSection(html, "Reactions", actions.Where(action => action.IsReaction), context);

        List<MonsterAction> legendary = [.. actions.Where(action => action.IsLegendary)];
        AppendActionSection(html, "Legendary Actions", legendary, context, legendary.Count > 0 ? LegendaryIntro(monster) : "");
        AppendActionSection(html, "Lair Actions", actions.Where(action => action.IsLair), context, monster.LairActionsIntro);
    }

    private static string LegendaryIntro(Monster monster)
    {
        int count = monster.LegendaryActionCount > 0 ? monster.LegendaryActionCount : UsualLegendaryActions;
        return $"This creature can take {StatBlockText.Number(count)} legendary action{(count > 1 ? "s" : "")}, choosing from the options below. "
            + "Only one legendary action can be used at a time and only at the end of another creature's turn. "
            + "It regains spent legendary actions at the start of its turn.";
    }

    /// <summary>A section with its header, its introduction, then its actions; nothing when it has neither.</summary>
    private static void AppendActionSection(StringBuilder html, string header, IEnumerable<MonsterAction> actions, StatBlockContext context, string intro = "")
    {
        List<MonsterAction> list = [.. actions];
        if (list.Count == 0 && string.IsNullOrWhiteSpace(intro))
        {
            return;
        }

        html.Append("<h3 class=\"section-header\">").Append(header).Append("</h3>");
        if (!string.IsNullOrWhiteSpace(intro))
        {
            html.Append("<div class=\"property-block\"><p>").Append(StatBlockText.Paragraphs(intro)).Append("</p></div>");
        }

        foreach (MonsterAction action in list)
        {
            AppendBlock(html, action.Name, StatBlockText.ActionDescription(action, context));
        }
    }

    private static void AppendRegionalEffects(StringBuilder html, Monster monster)
    {
        if (string.IsNullOrWhiteSpace(monster.RegionalEffects))
        {
            return;
        }

        html.Append("<h3 class=\"section-header\">Regional Effects</h3>")
            .Append("<div class=\"property-block\"><p>").Append(StatBlockText.Paragraphs(monster.RegionalEffects)).Append("</p></div>");
    }

    /// <summary>A labelled line of the top of the stat block; <paramref name="valueHtml"/> is already HTML.</summary>
    private static void AppendLine(StringBuilder html, string label, string valueHtml) =>
        html.Append("<div class=\"property-line\"><h4>").Append(label).Append(" </h4><p>").Append(valueHtml).Append("</p></div>");

    private static void AppendLineIfAny(StringBuilder html, string label, string valueHtml)
    {
        if (valueHtml.Length > 0)
        {
            AppendLine(html, label, valueHtml);
        }
    }

    /// <summary>A named trait or action; <paramref name="descriptionHtml"/> is already HTML.</summary>
    private static void AppendBlock(StringBuilder html, string name, string descriptionHtml) =>
        html.Append("<div class=\"property-block\"><h4>").Append(StatBlockText.Encode(name)).Append(". </h4><p>").Append(descriptionHtml).Append("</p></div>");
}
