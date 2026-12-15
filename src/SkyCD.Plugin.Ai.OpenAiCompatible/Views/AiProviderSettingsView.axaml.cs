using Avalonia.Controls;
using Avalonia.Interactivity;
using SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Views;

public partial class AiProviderSettingsView : UserControl
{
    public AiProviderSettingsView()
    {
        InitializeComponent();
    }

    public AiProviderSettingsView(AiProviderSettingsPageViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private void OnAddressLostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AiProviderSettingsPageViewModel viewModel)
            viewModel.ValidateAddress();
    }
}
