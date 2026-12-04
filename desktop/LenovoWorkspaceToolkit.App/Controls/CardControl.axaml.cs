using Avalonia;
using Avalonia.Controls;
using FluentIcons.Common;

namespace LenovoWorkspaceToolkit.App.Controls;

public partial class CardControl : UserControl
{
    public static readonly StyledProperty<string> TitleProperty =
        AvaloniaProperty.Register<CardControl, string>(nameof(Title), string.Empty);

    public static readonly StyledProperty<string> SubtitleProperty =
        AvaloniaProperty.Register<CardControl, string>(nameof(Subtitle), string.Empty);

    public static readonly StyledProperty<Symbol> IconSymbolProperty =
        AvaloniaProperty.Register<CardControl, Symbol>(nameof(IconSymbol), Symbol.Circle);

    public static readonly StyledProperty<bool> ShowIconProperty =
        AvaloniaProperty.Register<CardControl, bool>(nameof(ShowIcon), false);

    public static readonly StyledProperty<object?> ActionContentProperty =
        AvaloniaProperty.Register<CardControl, object?>(nameof(ActionContent));

    public string Title
    {
        get => GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Subtitle
    {
        get => GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public Symbol IconSymbol
    {
        get => GetValue(IconSymbolProperty);
        set
        {
            SetValue(IconSymbolProperty, value);
            SetValue(ShowIconProperty, true);
        }
    }

    public bool ShowIcon
    {
        get => GetValue(ShowIconProperty);
        set => SetValue(ShowIconProperty, value);
    }

    public object? ActionContent
    {
        get => GetValue(ActionContentProperty);
        set => SetValue(ActionContentProperty, value);
    }

    public bool HasSubtitle => !string.IsNullOrWhiteSpace(Subtitle);

    public CardControl()
    {
        InitializeComponent();
    }
}
