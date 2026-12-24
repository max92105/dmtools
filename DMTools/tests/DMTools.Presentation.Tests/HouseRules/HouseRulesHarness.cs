using DMTools.Core.Persistence;
using DMTools.Domain.HouseRules;
using DMTools.Presentation.Dialogs;
using DMTools.Presentation.HouseRules;
using DMTools.Presentation.Navigation;
using DMTools.Presentation.Notices;
using DMTools.Presentation.Services;
using DMTools.Presentation.Tests.Fakes;
using DMTools.TestKit.Fakes;
using Microsoft.Extensions.DependencyInjection;

namespace DMTools.Presentation.Tests.HouseRules;

/// <summary>The house rule pages with real navigation on in-memory rules and scripted dialogs.</summary>
internal sealed class HouseRulesHarness : IDisposable
{
    private readonly ServiceProvider _services;

    public HouseRulesHarness(params string[] titles)
    {
        for (int index = 0; index < titles.Length; index++)
        {
            Rules.Save(new HouseRule { Title = titles[index], Content = titles[index] + " text", SortOrder = index });
        }

        _services = new ServiceCollection()
            .AddSingleton<IHouseRuleRepository>(Rules)
            .AddSingleton<IDialogService>(Dialogs)
            .AddSingleton<INoticeService>(Notices)
            .AddSingleton<IClipboardService>(Outside)
            .AddSingleton<INavigationService, NavigationService>()
            .BuildServiceProvider();
        Navigation.ShowStartPage<HouseRulesViewModel>();
    }

    public InMemoryHouseRuleRepository Rules { get; } = new();

    public ScriptedDialogs Dialogs { get; } = new();

    public RecordedNotices Notices { get; } = new();

    public RecordedOutside Outside { get; } = new();

    public INavigationService Navigation => _services.GetRequiredService<INavigationService>();

    public HouseRulesViewModel List => (HouseRulesViewModel)Navigation.CurrentPage!;

    public HouseRuleEditorViewModel Editor => (HouseRuleEditorViewModel)Navigation.CurrentPage!;

    public void Dispose() => _services.Dispose();
}
