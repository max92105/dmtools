using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace DMTools.App.Controls;

/// <summary>A filter's from–to typed as text ("LEVEL 3 – 5"), bound both ways to the filter's two limits.</summary>
internal sealed partial class RangeField : UserControl
{
    public static readonly StyledProperty<string> LabelProperty = AvaloniaProperty.Register<RangeField, string>(nameof(Label), "");

    public static readonly StyledProperty<string> FromProperty =
        AvaloniaProperty.Register<RangeField, string>(nameof(From), "", defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<string> ToProperty =
        AvaloniaProperty.Register<RangeField, string>(nameof(To), "", defaultBindingMode: BindingMode.TwoWay);

    public RangeField() => InitializeComponent();

    /// <summary>"LEVEL".</summary>
    public string Label
    {
        get => GetValue(LabelProperty);
        set => SetValue(LabelProperty, value);
    }

    public string From
    {
        get => GetValue(FromProperty);
        set => SetValue(FromProperty, value);
    }

    public string To
    {
        get => GetValue(ToProperty);
        set => SetValue(ToProperty, value);
    }
}
