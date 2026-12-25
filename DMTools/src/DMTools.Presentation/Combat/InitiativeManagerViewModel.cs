using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DMTools.Core.Combat;
using DMTools.Core.Encounters;
using DMTools.Core.Loot;
using DMTools.Core.Persistence;
using DMTools.Core.StatBlocks;
using DMTools.Domain.Characters;
using DMTools.Domain.Combat;
using DMTools.Domain.Monsters;
using DMTools.Domain.Rules;
using DMTools.Presentation.Characters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Encounters;
using DMTools.Presentation.Monsters;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;

namespace DMTools.Presentation.Combat;

/// <summary>
/// The Initiative Manager, as DM Tools 1.x has it: monsters (filtered, with HP, AC, a name, a quantity and a wave) and
/// characters join the fight; the turn moves round; initiatives are typed, nudged or rolled again; damage, healing,
/// conditions and exhaustion; the stat block of the monster whose turn it is. The fight is saved after each change, so
/// it survives anything, and read again each time the page is shown.
/// </summary>
public sealed partial class InitiativeManagerViewModel : PageViewModel, IDisposable
{
    public const int MaxQuantity = 99;

    /// <summary>The five wave colours of 1.x, the first one by default.</summary>
    public static readonly IReadOnlyList<string> WaveColors = [InitiativeEntry.DefaultWaveColor, "#CC4433", "#5599CC", "#55BB66", "#9955BB"];

    private readonly IInitiativeRepository _fight;
    private readonly IMonsterRepository _monsters;
    private readonly IPlayerCharacterRepository _characters;
    private readonly IEncounterRepository _encounters;
    private readonly IDialogService _dialogs;
    private readonly INoticeService _notices;
    private readonly InitiativeTracker _tracker;
    private IReadOnlyList<PlayerCharacter> _allCharacters = [];
    private Guid _statBlockMonsterId;
    private bool _saveFailed;

    public InitiativeManagerViewModel(
        IInitiativeRepository fight,
        IMonsterRepository monsters,
        IPlayerCharacterRepository characters,
        IEncounterRepository encounters,
        IDialogService dialogs,
        INoticeService notices,
        IDiceRoller dice,
        TimeProvider time)
    {
        _fight = fight;
        _monsters = monsters;
        _characters = characters;
        _encounters = encounters;
        _dialogs = dialogs;
        _notices = notices;
        _tracker = new InitiativeTracker(fight.Load(), dice);
        Picker = new MonsterPicker(time);
        Picker.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(MonsterPicker.Selected))
            {
                OnMonsterChosen();
            }
        };
        Players = [];
        NameOverride = PlayerSearch = StatBlockHtml = StatBlockTitle = StatBlockKey = CharacterTurn = "";
        Quantity = Wave = 1;
        WaveColor = WaveColors[0];
        IsMonsterMode = true;
    }

    public override string Title => "Initiative Manager";

    /// <summary>The sidebar shows the monsters (else the players).</summary>
    [ObservableProperty]
    public partial bool IsMonsterMode { get; set; }

    /// <summary>The monsters to add, filtered.</summary>
    public MonsterPicker Picker { get; }

    /// <summary>Each one's hit points: the monster's, changeable.</summary>
    [ObservableProperty]
    public partial int HitPoints { get; set; }

    [ObservableProperty]
    public partial int ArmorClass { get; set; }

    /// <summary>A name instead of "3 - Goblin"; empty for none.</summary>
    [ObservableProperty]
    public partial string NameOverride { get; set; }

    [ObservableProperty]
    public partial int Quantity { get; set; }

    [ObservableProperty]
    public partial int Wave { get; set; }

    [ObservableProperty]
    public partial string WaveColor { get; set; }

    [ObservableProperty]
    public partial string PlayerSearch { get; set; }

    [ObservableProperty]
    public partial IReadOnlyList<PlayerRow> Players { get; private set; }

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(OpenPlayerCommand))]
    public partial PlayerRow? SelectedPlayer { get; set; }

    /// <summary>The fight, in initiative order.</summary>
    public ObservableCollection<CombatantRow> Combatants { get; } = [];

    /// <summary>The stat block shown: the monster whose turn it is, or the one asked for.</summary>
    [ObservableProperty]
    public partial string StatBlockHtml { get; private set; }

    [ObservableProperty]
    public partial string StatBlockTitle { get; private set; }

    /// <summary>The monster whose stat block is shown (another one opens at its top).</summary>
    [ObservableProperty]
    public partial string StatBlockKey { get; private set; }

    /// <summary>"Aria — player character" while it is a character's turn (in place of the stat block); empty otherwise.</summary>
    [ObservableProperty]
    public partial string CharacterTurn { get; private set; }

    /// <summary>The combatant whose turn it is (the view brings it into view).</summary>
    public CombatantRow? CurrentRow => Combatants.FirstOrDefault(row => row.IsCurrentTurn);

    public bool CanUndo => _tracker.CanUndo;

    /// <summary>"Round order: 5 combatants"; "No one in the fight yet." when empty.</summary>
    public string CountText => Combatants.Count == 0 ? "No one in the fight yet." : Combatants.Count == 1 ? "1 combatant" : $"{Combatants.Count} combatants";

    /// <summary>
    /// Reads the monsters and characters again (another page may have changed them) and shows the fight, read when the
    /// page was made (an encounter run into it is already there, with its Undo).
    /// </summary>
    public override void OnShown()
    {
        Picker.Load(_monsters.GetAll());
        _allCharacters = _characters.GetAll();
        FollowHighestWave();
        ShowFight();
        ShowTurn(_tracker.Current);
    }

    public void Dispose() => Picker.Dispose();

    /// <summary>
    /// Adds an encounter's monsters to the fight in progress (Run Encounter, Load Encounter): into a fight that already
    /// has monsters, as the next wave; a monster deleted since is left out and named.
    /// </summary>
    public void AddEncounter(IEnumerable<EncounterLine> lines)
    {
        ArgumentNullException.ThrowIfNull(lines);
        Change(() =>
        {
            int highestWave = _tracker.HighestWave;
            if (highestWave > 0)
            {
                Wave = highestWave + 1;
                WaveColor = WaveColors[(Wave - 1) % WaveColors.Count];
            }

            List<string> missing = [];
            foreach (EncounterLine line in lines)
            {
                if (_monsters.FindStatBlock(line.MonsterId) is { } statBlock)
                {
                    _tracker.AddMonsters(ArrivalOf(statBlock, statBlock.Monster.HitPoints, statBlock.Monster.ArmorClass, line.Quantity, ""));
                }
                else
                {
                    missing.Add(line.MonsterName.Length > 0 ? line.MonsterName : EncounterLineRow.UnknownMonster);
                }
            }

            ReportArrival(highestWave, missing);
        });
    }

    private void ReportArrival(int highestWave, List<string> missing)
    {
        List<string> notes = [];
        if (highestWave > 0)
        {
            notes.Add($"Added to the fight in progress as wave {Wave}.");
        }

        if (missing.Count > 0)
        {
            notes.Add("Left out (deleted since): " + string.Join(", ", missing) + ".");
        }

        if (notes.Count > 0)
        {
            _notices.Show(string.Join(" ", notes));
        }
    }

    /// <summary>A monster chosen: its HP and AC fill the boxes, the name override is emptied.</summary>
    private void OnMonsterChosen()
    {
        Monster? monster = Picker.SelectedMonster;
        HitPoints = monster?.HitPoints ?? 0;
        ArmorClass = monster?.ArmorClass ?? 0;
        NameOverride = "";
        AddMonstersCommand.NotifyCanExecuteChanged();
    }

    partial void OnPlayerSearchChanged(string value) => RefreshPlayers();

    [RelayCommand]
    private void ShowMonsters() => IsMonsterMode = true;

    [RelayCommand]
    private void ShowPlayers() => IsMonsterMode = false;

    [RelayCommand]
    private void ChooseWaveColor(string color) => WaveColor = color;

    private bool CanAddMonsters() => Picker.Selected is not null;

    /// <summary>Adds the monster chosen, with the HP, AC, name, quantity and wave given; the quantity goes back to 1.</summary>
    [RelayCommand(CanExecute = nameof(CanAddMonsters))]
    private void AddMonsters()
    {
        MonsterChoice chosen = Picker.Selected!;
        if (_monsters.FindStatBlock(chosen.Id) is not { } statBlock)
        {
            _notices.Show(chosen.Name + " was deleted.");
            return;
        }

        Change(() => _tracker.AddMonsters(ArrivalOf(statBlock, HitPoints, ArmorClass, Quantity, NameOverride)));
        Quantity = 1;
    }

    /// <summary>Adds a saved encounter's monsters, chosen in the Load Encounter dialog.</summary>
    [RelayCommand]
    private async Task LoadEncounterAsync()
    {
        var form = new LoadEncounterForm(_encounters.GetAll());
        if (await _dialogs.ShowFormAsync(form) && form.Chosen is { } encounter)
        {
            AddEncounter(EncounterDraft.From(encounter, _encounters.GetEntries(encounter.Id)).Lines);
        }
    }

    [RelayCommand]
    private void RollPlayer(PlayerRow player) => player.Initiative = _tracker.RollInitiative(player.Character.InitiativeBonus);

    private static bool CanAddPlayer(PlayerRow? player) => player is { IsInTheFight: false };

    [RelayCommand(CanExecute = nameof(CanAddPlayer))]
    private void AddPlayer(PlayerRow player) => Change(() => _tracker.AddCharacter(player.Character, player.Initiative));

    [RelayCommand]
    private async Task NewPlayerAsync() => await EditPlayerAsync(PcEditorForm.NewCharacter(), isNew: true);

    private bool CanOpenPlayer(PlayerRow? player) => (player ?? SelectedPlayer) is not null;

    /// <summary>Edits a character: the row's (its Edit) or the one chosen (a double click, Enter).</summary>
    [RelayCommand(CanExecute = nameof(CanOpenPlayer))]
    private async Task OpenPlayerAsync(PlayerRow? player) => await EditPlayerAsync((player ?? SelectedPlayer)!.Character, isNew: false);

    [RelayCommand]
    private void NextTurn() => MoveTurn(1);

    [RelayCommand]
    private void PreviousTurn() => MoveTurn(-1);

    [RelayCommand]
    private void RerollMonsters() => Change(_tracker.RerollMonsters);

    [RelayCommand]
    private void RerollPlayers() => Change(_tracker.RerollCharacters);

    [RelayCommand]
    private void RerollAll() => Change(_tracker.RerollAll);

    /// <summary>Ends the fight, after asking (one click lost a whole fight in 1.x); the wave goes back to 1.</summary>
    [RelayCommand]
    private async Task ResetAsync()
    {
        if (Combatants.Count == 0 || !await _dialogs.ConfirmAsync("End the fight", "End the fight? Every combatant is removed.", "End the fight"))
        {
            return;
        }

        Change(_tracker.Clear);
        Wave = 1;
        WaveColor = WaveColors[0];
    }

    [RelayCommand]
    private void Remove(CombatantRow row) => Change(() => _tracker.Remove(row.Entry));

    [RelayCommand]
    private void Reroll(CombatantRow row) => Change(() => _tracker.Reroll(row.Entry));

    [RelayCommand]
    private void RaiseInitiative(CombatantRow row) => Change(() => _tracker.SetInitiative(row.Entry, row.Entry.Initiative + 1));

    [RelayCommand]
    private void LowerInitiative(CombatantRow row) => Change(() => _tracker.SetInitiative(row.Entry, row.Entry.Initiative - 1));

    /// <summary>Takes the amount typed away; a monster at 0 leaves the fight.</summary>
    [RelayCommand]
    private void Damage(CombatantRow row)
    {
        int amount = row.AmountValue;
        Change(() =>
        {
            if (_tracker.Damage(row.Entry, amount))
            {
                _notices.Show(row.Name + " is down: removed from the fight (Undo brings it back).");
            }
        });
        row.AmountText = "";
    }

    [RelayCommand]
    private void Heal(CombatantRow row)
    {
        int amount = row.AmountValue;
        Change(() => InitiativeTracker.Heal(row.Entry, amount));
        row.AmountText = "";
    }

    /// <summary>Takes back the last change of the fight.</summary>
    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        if (!_tracker.CanUndo)
        {
            return;
        }

        Guid? turnBefore = _tracker.Current?.Id;
        _tracker.Undo();
        Save();
        FollowHighestWave();
        ShowFight();
        ShowTurnIfMoved(turnBefore);
    }

    /// <summary>Removes one condition (a click on it).</summary>
    [RelayCommand]
    private void RemoveCondition(ConditionChip chip) => Change(() => Conditions.Named(chip.Condition)?.Set(chip.Row.Entry, false));

    [RelayCommand]
    private async Task EditConditionsAsync(CombatantRow row)
    {
        var form = new ConditionsForm(row.Entry);
        if (await _dialogs.ShowFormAsync(form))
        {
            Change(() => form.ApplyTo(row.Entry));
        }
    }

    [RelayCommand]
    private void ShowStatBlock(CombatantRow row) => ShowTurn(row.Entry);

    /// <summary>A new initiative typed in its box: the combatant takes its place (a text that is not a number is dropped).</summary>
    public void CommitInitiative(CombatantRow row, string typed)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (!_tracker.Entries.Contains(row.Entry))
        {
            return;
        }

        if (int.TryParse(typed.Trim(), System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int initiative)
            && initiative != row.Entry.Initiative)
        {
            Change(() => _tracker.SetInitiative(row.Entry, initiative));
        }
    }

    /// <summary>A new name typed in its box (an empty one is dropped).</summary>
    public void CommitName(CombatantRow row, string typed)
    {
        ArgumentNullException.ThrowIfNull(row);
        if (_tracker.Entries.Contains(row.Entry) && typed.Trim() is { Length: > 0 } name && name != row.Entry.Name)
        {
            Change(() => row.Entry.Name = name);
        }
    }

    private async Task EditPlayerAsync(PlayerCharacter character, bool isNew)
    {
        var form = new PcEditorForm(character, isNew);
        if (!await _dialogs.ShowFormAsync(form))
        {
            return;
        }

        PlayerCharacter saved = form.ToCharacter();
        _characters.Save(saved);
        _notices.Show(saved.Name + " saved.");
        _allCharacters = _characters.GetAll();
        Change(() => _tracker.UpdateCharacter(saved));
    }

    private MonsterArrival ArrivalOf(MonsterStatBlock statBlock, int hitPoints, int armorClass, int quantity, string nameOverride)
    {
        int dexterity = statBlock.AbilityScores.FirstOrDefault(score => score.AbilityId == Abilities.Dexterity.Id)?.Score ?? AbilityModifier.AverageScore;
        Monster monster = statBlock.Monster;
        return new MonsterArrival(
            monster.Id, monster.Name, AbilityModifier.For(dexterity), hitPoints, armorClass, monster.ConditionImmunities ?? "",
            Math.Clamp(quantity, 1, MaxQuantity), nameOverride, Math.Max(1, Wave), WaveColor);
    }

    private void MoveTurn(int direction)
    {
        Change(() => _tracker.MoveTurn(direction));
    }

    /// <summary>
    /// The one way the fight changes: remembered for Undo, changed, saved and shown (a change that changed nothing is
    /// neither remembered nor saved; the fight is shown even when the change failed).
    /// </summary>
    private void Change(Action change)
    {
        Guid? turnBefore = _tracker.Current?.Id;
        _tracker.Remember();
        try
        {
            change();
        }
        finally
        {
            if (_tracker.KeepIfChanged())
            {
                Save();
            }

            ShowFight();
            ShowTurnIfMoved(turnBefore);
        }
    }

    /// <summary>The wave box follows the highest wave of the fight, in its colour (1 and the first colour when there is none).</summary>
    private void FollowHighestWave()
    {
        int highest = _tracker.HighestWave;
        Wave = Math.Max(1, highest);
        WaveColor = _tracker.Entries.FirstOrDefault(entry => entry.MonsterId != Guid.Empty && entry.Wave == highest)?.WaveColor ?? WaveColors[0];
    }

    private void ShowTurnIfMoved(Guid? turnBefore)
    {
        if (_tracker.Current?.Id != turnBefore)
        {
            ShowTurn(_tracker.Current);
        }
    }

    /// <summary>Saves the fight; a save that fails keeps it in memory, says so once, and is tried again at the next change.</summary>
    private void Save()
    {
        try
        {
            _fight.Save(_tracker.Entries);
            _saveFailed = false;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            if (!_saveFailed)
            {
                _notices.Show("The fight could not be saved (" + exception.Message + "): it is kept while this page is open, and saved at the next change.");
            }

            _saveFailed = true;
        }
    }

    /// <summary>Shows the fight; the turn is brought into view only when it moved.</summary>
    private void ShowFight()
    {
        Guid? currentBefore = CurrentRow?.Entry.Id;
        ShowRows();
        RefreshPlayers();
        OnPropertyChanged(nameof(CountText));
        if (CurrentRow?.Entry.Id != currentBefore)
        {
            OnPropertyChanged(nameof(CurrentRow));
        }

        OnPropertyChanged(nameof(CanUndo));
        UndoCommand.NotifyCanExecuteChanged();
    }

    /// <summary>
    /// The rows follow the fight in place (a row is kept for its combatant, moved, added or removed): a click on a row's
    /// button is not lost when a box left commits, and the amounts typed stay.
    /// </summary>
    private void ShowRows()
    {
        IReadOnlyList<InitiativeEntry> entries = _tracker.Entries;
        HashSet<Guid> ids = [.. entries.Select(entry => entry.Id)];
        for (int index = Combatants.Count - 1; index >= 0; index--)
        {
            if (!ids.Contains(Combatants[index].Entry.Id))
            {
                Combatants.RemoveAt(index);
            }
        }

        for (int index = 0; index < entries.Count; index++)
        {
            int at = IndexOfRow(entries[index].Id);
            if (at < 0)
            {
                Combatants.Insert(index, new CombatantRow(entries[index]));
                continue;
            }

            if (at != index)
            {
                Combatants.Move(at, index);
            }

            Combatants[index].Show(entries[index]);
        }
    }

    private int IndexOfRow(Guid entryId)
    {
        for (int index = 0; index < Combatants.Count; index++)
        {
            if (Combatants[index].Entry.Id == entryId)
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>
    /// Shows whose turn it is beside the fight: a monster's stat block (the same monster is not drawn again), or a line
    /// for a character in its place.
    /// </summary>
    private void ShowTurn(InitiativeEntry? entry)
    {
        bool isCharacter = entry is not null && entry.MonsterId == Guid.Empty;
        CharacterTurn = isCharacter ? entry!.Name + " \u2014 player character" : "";
        if (isCharacter || (entry is not null && entry.MonsterId == _statBlockMonsterId))
        {
            return;
        }

        if (entry is null || _monsters.FindStatBlock(entry.MonsterId) is not { } statBlock)
        {
            ClearStatBlock();
            return;
        }

        _statBlockMonsterId = entry.MonsterId;
        StatBlockKey = entry.MonsterId.ToString();
        StatBlockTitle = statBlock.Monster.Name;
        StatBlockHtml = StatBlockRenderer.Render(statBlock, StatBlockFonts.Embedded);
    }

    /// <summary>No stat block: no turn, or a monster deleted since it joined.</summary>
    private void ClearStatBlock()
    {
        _statBlockMonsterId = Guid.Empty;
        StatBlockKey = StatBlockTitle = StatBlockHtml = "";
    }

    /// <summary>The characters searched, those already in the fight marked (their initiatives typed are kept).</summary>
    private void RefreshPlayers()
    {
        Dictionary<Guid, int> typed = Players.ToDictionary(player => player.Character.Id, player => player.Initiative);
        Guid? selectedId = SelectedPlayer?.Character.Id;
        string search = PlayerSearch.Trim();
        Players =
        [
            .. _allCharacters.Where(character => character.Name.Contains(search, StringComparison.OrdinalIgnoreCase))
                .Select(character => new PlayerRow(character) { Initiative = typed.GetValueOrDefault(character.Id), IsInTheFight = _tracker.Has(character) }),
        ];
        SelectedPlayer = Players.FirstOrDefault(player => player.Character.Id == selectedId);
    }
}
