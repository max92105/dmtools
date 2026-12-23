using DMTools.Core.Persistence;
using DMTools.Domain;
using DMTools.Domain.HouseRules;
using DMTools.Persistence.Documents;

namespace DMTools.Persistence.Repositories;

internal sealed class HouseRuleRepository(DatabaseConnection connection) : IHouseRuleRepository
{
    public IReadOnlyList<HouseRule> GetAll() =>
        connection.Read(database => database.HouseRules().FindAll()
            .OrderBy(rule => rule.SortOrder)
            .ThenBy(rule => rule.Title, TextOrder.Names)
            .ToList());

    public void Save(HouseRule rule) => connection.Write(database => database.HouseRules().Upsert(rule));

    public void SaveOrder(IReadOnlyList<HouseRule> rules)
    {
        rules.NumberInOrder();
        connection.Write(database => database.HouseRules().Update(rules));
    }

    public void Delete(Guid ruleId) => connection.Write(database => database.HouseRules().Delete(ruleId));
}
