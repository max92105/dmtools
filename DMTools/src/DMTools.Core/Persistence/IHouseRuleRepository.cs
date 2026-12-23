using DMTools.Domain.HouseRules;

namespace DMTools.Core.Persistence;

/// <summary>The house rules.</summary>
public interface IHouseRuleRepository
{
    /// <summary>Every rule, in list order then by title.</summary>
    IReadOnlyList<HouseRule> GetAll();

    /// <summary>Creates or updates a rule.</summary>
    void Save(HouseRule rule);

    /// <summary>Saves the order of the rules: each one's position in <paramref name="rules"/> becomes its sort order.</summary>
    void SaveOrder(IReadOnlyList<HouseRule> rules);

    void Delete(Guid ruleId);
}
