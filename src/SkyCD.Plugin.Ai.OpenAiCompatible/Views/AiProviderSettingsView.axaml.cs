using Avalonia.Controls;
using Avalonia.Interactivity;
using SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;
using SkyCD.UI.Controls.Selectors.MultiSelectDropdown;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Views;

public partial class AiProviderSettingsView : UserControl
{
    public AiProviderSettingsView()
    {
        InitializeComponent();
        AiProviderComboBox.ContainerPrepared += OnProviderContainerPrepared;
    }

    private static void OnProviderContainerPrepared(object? sender, ContainerPreparedEventArgs e)
    {
        if (e.Container is ComboBoxItem item)
        {
            var isSectionHeader = item.DataContext is SelectionSectionHeader;
            item.IsEnabled = !isSectionHeader;
            item.Focusable = !isSectionHeader;
        }
    }

    public AiProviderSettingsView(AiProviderSettingsPageViewModel viewModel) : this()
    {
        DataContext = viewModel;
    }

    private void OnAddressLostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AiProviderSettingsPageViewModel viewModel)
        {
            viewModel.ValidateAddress();
            viewModel.OnProviderEndpointCommitted();
        }
    }

    private void OnApiKeyLostFocus(object? sender, RoutedEventArgs e)
    {
        if (DataContext is AiProviderSettingsPageViewModel viewModel)
            viewModel.OnProviderCredentialsCommitted();
    }
}
