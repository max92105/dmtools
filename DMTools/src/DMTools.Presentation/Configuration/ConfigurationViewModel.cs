using DMTools.Core.Persistence;
using DMTools.Domain.Monsters;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;

namespace DMTools.Presentation.Configuration;

/// <summary>Configuration: the system check, and the lists of monster types and subtypes.</summary>
public sealed class ConfigurationViewModel : PageViewModel
{
    public ConfigurationViewModel(
        ISystemFacts facts,
        IMonsterTypeRepository monsterTypes,
        IMonsterRepository monsters,
        IDialogService dialogs,
        INoticeService notices,
        ILauncherService launcher,
        IClipboardService clipboard)
    {
        SystemCheck = new SystemCheck(facts, launcher, clipboard, notices);
        Types = new LookupListViewModel(
            "type",
            new LookupListStore(monsterTypes.GetTypes, monsterTypes.SaveType, monsterTypes.DeleteType, name => CountUsing(monsters, name, monster => monster.Type)),
            dialogs,
            notices);
        Subtypes = new LookupListViewModel(
            "subtype",
            new LookupListStore(monsterTypes.GetSubtypes, monsterTypes.SaveSubtype, monsterTypes.DeleteSubtype, name => CountUsing(monsters, name, monster => monster.Subtype)),
            dialogs,
            notices);
    }

    public override string Title => "Configuration";

    public SystemCheck SystemCheck { get; }

    public LookupListViewModel Types { get; }

    public LookupListViewModel Subtypes { get; }

    private static int CountUsing(IMonsterRepository monsters, string name, Func<Monster, string> field) =>
        monsters.GetAll().Count(monster => string.Equals(field(monster), name, StringComparison.OrdinalIgnoreCase));
}
