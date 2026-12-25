using DMTools.Domain.Loot;
using DMTools.Presentation.Loot;
using static DMTools.Presentation.Tests.Loot.LootHarness;

namespace DMTools.Presentation.Tests.Loot;

public sealed class LootTablesTests
{
    [Fact]
    public void A_new_table_is_chosen_with_its_name_ready_to_type()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = loot.Page.TablesPanel;
        bool ready = false;
        tables.NameReadyToType += (_, _) => ready = true;

        tables.NewTableCommand.Execute(null);

        Assert.Equal((LootTablesPanel.NewTableName, LootTablesPanel.NewTableName), (tables.SelectedTable?.Name, tables.TableName));
        Assert.True(ready);
    }

    [Fact]
    public async Task Renaming_takes_the_name_typed_and_an_empty_name_puts_it_back()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = loot.Page.TablesPanel;
        tables.NewTableCommand.Execute(null);

        tables.TableName = "  Goblin Pockets ";
        await tables.RenameTableCommand.ExecuteAsync(null);
        Assert.Equal("Goblin Pockets", loot.Store.GetTables().Single().Name);

        tables.TableName = " ";
        await tables.RenameTableCommand.ExecuteAsync(null);
        Assert.Equal("Goblin Pockets", tables.TableName);
    }

    [Fact]
    public async Task A_DMG_table_asks_before_a_rename_or_a_delete()
    {
        using var loot = new LootHarness();
        loot.Store.SaveTable(new LootTable { Name = "DMG Magic Item Table A", Source = LootTable.DungeonMastersGuideSource });
        loot.Page.OnShown();
        LootTablesPanel tables = loot.Page.TablesPanel;
        loot.Page.Mode = LootGeneratorViewModel.TablesMode;
        Assert.Equal("DMG table", tables.SourceLine);

        tables.TableName = "My Table A";
        loot.Dialogs.Confirmations.Enqueue(false);
        await tables.RenameTableCommand.ExecuteAsync(null);
        Assert.Equal(("DMG Magic Item Table A", "DMG Magic Item Table A"), (tables.TableName, loot.Store.GetTables().Single().Name));
        Assert.Contains(loot.Dialogs.Asked, question => question.Contains("Hoard treasure rolls find the DMG tables", StringComparison.Ordinal));

        loot.Dialogs.Confirmations.Enqueue(false);
        await tables.DeleteTableCommand.ExecuteAsync(null);
        Assert.Contains(loot.Dialogs.Asked, question => question.Contains("does not come back", StringComparison.Ordinal));
        Assert.Single(loot.Store.GetTables());
    }

    [Fact]
    public async Task Another_table_chosen_while_a_DMG_rename_is_asked_is_neither_renamed_nor_left()
    {
        using var loot = new LootHarness();
        loot.Store.SaveTable(new LootTable { Name = "DMG Magic Item Table A", Source = LootTable.DungeonMastersGuideSource });
        loot.Store.SaveTable(new LootTable { Name = "Pockets" });
        loot.Page.OnShown();
        LootTablesPanel tables = loot.Page.TablesPanel;
        tables.SelectedTable = tables.Tables.Single(table => table.Name == "DMG Magic Item Table A");
        tables.TableName = "Renamed";
        LootTable pockets = tables.Tables.Single(table => table.Name == "Pockets");
        loot.Dialogs.OnConfirm = () =>
        {
            tables.SelectedTable = pockets;
            return false;
        };

        await tables.RenameTableCommand.ExecuteAsync(null);

        Assert.Equal(("Pockets", "Pockets"), (tables.SelectedTable?.Name, tables.TableName));
        Assert.Equal(["Pockets", "DMG Magic Item Table A"], loot.Store.GetTables().Select(table => table.Name));
    }

    [Fact]
    public async Task After_the_last_table_is_deleted_ADD_TO_asks_for_a_table_again()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = loot.Page.TablesPanel;
        tables.NewTableCommand.Execute(null);
        loot.Dialogs.Confirmations.Enqueue(true);
        await tables.DeleteTableCommand.ExecuteAsync(null);

        loot.ChooseItem("Potion of Healing");
        await loot.Page.AddToTableCommand.ExecuteAsync(null);

        Assert.Null(loot.Page.AddToTarget);
        Assert.Contains(loot.Dialogs.Asked, message => message.StartsWith("Create a loot table first", StringComparison.Ordinal));
    }

    [Fact]
    public void A_line_added_by_name_goes_last_linked_to_the_item_of_that_name()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = loot.Page.TablesPanel;
        tables.NewTableCommand.Execute(null);

        foreach (string name in new[] { "bag of holding", "3d6*10 gp" })
        {
            tables.NewLineName = name;
            tables.AddLineCommand.Execute(null);
        }

        Assert.Equal(["Bag of Holding", "3d6*10 gp"], tables.Lines.Select(line => line.Name));
        Assert.Equal((Holding.Id, Guid.Empty), (tables.Lines[0].ItemId, tables.Lines[1].ItemId));
        Assert.Equal([0, 1], loot.Store.GetEntries(tables.SelectedTable!.Id).Select(entry => entry.SortOrder));
        Assert.Equal("", tables.NewLineName);
    }

    [Fact]
    public void A_weight_or_quantity_committed_is_saved_corrected_and_the_chances_follow()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = AddTwoLines(loot);
        TableLineRow first = tables.Lines[0];
        Assert.Equal(["50 %", "50 %"], tables.Lines.Select(line => line.Chance));

        first.CommitWeight("abc");
        Assert.Equal("1", first.WeightText);
        first.CommitWeight("3");
        first.CommitQuantity("lots");

        LootTableEntry saved = loot.Store.GetEntries(tables.SelectedTable!.Id)[0];
        Assert.Equal((3, "1"), (saved.Weight, saved.Quantity));
        Assert.Equal(["75 %", "25 %"], tables.Lines.Select(line => line.Chance));

        first.CommitWeight("-2");
        Assert.Equal(0, loot.Store.GetEntries(tables.SelectedTable.Id)[0].Weight);
    }

    [Fact]
    public async Task An_item_renamed_while_its_table_is_shown_keeps_its_new_name_after_a_weight_edit()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = AddTwoLines(loot);
        loot.ChooseItem("Bag of Holding");
        await loot.Page.EditItemCommand.ExecuteAsync(null);
        loot.Editor.ItemName = "Bag of Plenty";
        loot.Editor.SaveCommand.Execute(null);
        await loot.Navigation.GoBackAsync();

        tables.Lines[0].CommitWeight("5");

        LootTableEntry saved = loot.Store.GetEntries(tables.SelectedTable!.Id)[0];
        Assert.Equal(("Bag of Plenty", 5), (saved.Name, saved.Weight));
        Assert.Equal("Bag of Plenty", tables.Lines[0].Name);
    }

    [Fact]
    public async Task A_line_of_a_deleted_item_becomes_a_name_only()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = AddTwoLines(loot);
        loot.ChooseItem("Bag of Holding");
        loot.Dialogs.Confirmations.Enqueue(true);

        await loot.Page.DeleteItemCommand.ExecuteAsync(null);
        tables.SelectedLine = tables.Lines[0];

        Assert.Equal(Guid.Empty, tables.Lines[0].ItemId);
        Assert.Equal("Bag of Holding — not in the item list (no details).", loot.Page.Details.Message);
    }

    [Fact]
    public void A_roll_on_the_table_adds_its_loot_and_its_log()
    {
        using var loot = new LootHarness();
        LootTablesPanel tables = AddTwoLines(loot);
        tables.RollCountText = "2";

        loot.Page.RollTableCommand.Execute(null);

        KeptLoot bag = Assert.Single(loot.Session.Loot);
        Assert.Equal(("Bag of Holding", 2), (bag.Loot.Name, bag.Quantity));
        Assert.StartsWith("2 rolls on My Table", loot.Session.Log, StringComparison.Ordinal);
    }

    [Fact]
    public async Task An_item_of_the_list_is_added_to_the_table_shown_or_else_asks_for_a_table()
    {
        using var loot = new LootHarness();
        loot.ChooseItem("Potion of Healing");
        await loot.Page.AddToTableCommand.ExecuteAsync(null);
        Assert.Contains(loot.Dialogs.Asked, message => message.StartsWith("Create a loot table first", StringComparison.Ordinal));

        LootTablesPanel tables = AddTwoLines(loot);
        loot.ChooseItem("Potion of Healing");
        await loot.Page.AddToTableCommand.ExecuteAsync(null);

        Assert.Equal("Potion of Healing", tables.Lines[^1].Name);
        Assert.Contains("Potion of Healing added to My Table.", loot.Notices.Shown);
    }

    private static LootTablesPanel AddTwoLines(LootHarness loot)
    {
        LootTablesPanel tables = loot.Page.TablesPanel;
        tables.NewTableCommand.Execute(null);
        tables.TableName = "My Table";
        tables.RenameTableCommand.Execute(null);
        foreach (string name in new[] { "Bag of Holding", "Longsword" })
        {
            tables.NewLineName = name;
            tables.AddLineCommand.Execute(null);
        }

        return tables;
    }
}
