using Controllers.Controllers;
using DMTools.Core.Loot;
using System;
using System.Collections.Generic;
using System.Linq;
using Domain = DMTools.Domain;
using Legacy = Data.Objects;

namespace DMTools.Helpers
{
    /// <summary>
    /// The Loot Generator's catalog for DMTools.Core's TreasureRoller: the screen's own items, spells and tables (copied
    /// one way when a roll needs them), so a roll sees exactly what the screen shows.
    /// </summary>
    public sealed class ScreenLootCatalog : ILootCatalog
    {
        private readonly IDictionary<Guid, Legacy.Item> _itemsById;
        private readonly IReadOnlyList<Legacy.LootTable> _tables;

        public ScreenLootCatalog(IDictionary<Guid, Legacy.Item> itemsById, IReadOnlyList<Domain.Spells.Spell> spells, IReadOnlyList<Legacy.LootTable> tables)
        {
            _itemsById = itemsById;
            Spells = spells;
            _tables = tables;
        }

        public IReadOnlyList<Domain.Spells.Spell> Spells { get; }

        public Domain.Loot.Item FindItem(Guid itemId) => _itemsById.TryGetValue(itemId, out var item) ? LegacyCopies.Of(item) : null;

        public Domain.Loot.Item FindItemNamed(string name)
            => LegacyCopies.Of(_itemsById.Values.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)));

        public Domain.Loot.LootTable FindTableNamed(string name)
        {
            var table = _tables.FirstOrDefault(found => string.Equals(found.Name, name, StringComparison.OrdinalIgnoreCase));
            return table == null ? null : LegacyCopies.Of(table);
        }

        public IReadOnlyList<Domain.Loot.LootTableEntry> EntriesOf(Guid tableId)
            => LootGeneratorDataController.LoadEntries(tableId).Select(LegacyCopies.Of).ToList();
    }
}
