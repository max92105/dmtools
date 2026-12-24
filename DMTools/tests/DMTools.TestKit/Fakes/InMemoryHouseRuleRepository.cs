using DMTools.Core.Persistence;
using DMTools.Domain.HouseRules;

namespace DMTools.TestKit.Fakes;

/// <summary>House rules kept in memory, in the real repository's order (sort order, then title), as copies.</summary>
public sealed class InMemoryHouseRuleRepository : IHouseRuleRepository
{
    private readonly Dictionary<Guid, HouseRule> _rules = [];

    public IReadOnlyList<HouseRule> GetAll() =>
        [.. _rules.Values.OrderBy(rule => rule.SortOrder).ThenBy(rule => rule.Title, StringComparer.Ordinal).Select(Copy)];

    public void Save(HouseRule rule) => _rules[rule.Id] = Copy(rule);

    public void SaveOrder(IReadOnlyList<HouseRule> rules)
    {
        for (int index = 0; index < rules.Count; index++)
        {
            HouseRule rule = Copy(rules[index]);
            rule.SortOrder = index;
            _rules[rule.Id] = rule;
        }
    }

    public void Delete(Guid ruleId) => _rules.Remove(ruleId);

    private static HouseRule Copy(HouseRule rule) =>
        new() { Id = rule.Id, Title = rule.Title, Content = rule.Content, SortOrder = rule.SortOrder };
}
