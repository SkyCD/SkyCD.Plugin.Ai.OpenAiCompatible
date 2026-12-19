using System;
using System.Collections.Generic;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Layout;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SkyCD.Plugin.Ai.OpenAiCompatible;
using SkyCD.Plugin.Ai.OpenAiCompatible.Configuration;
using SkyCD.Plugin.Ai.OpenAiCompatible.Models;
using SkyCD.Plugin.Ai.OpenAiCompatible.Views;
using SkyCD.TestSupport;
using SkyCD.UI.Controls.Inputs;
using SkyCD.UI.Controls.Selectors.MultiSelectDropdown;
using SkyCD.UI.Localization;
using Xunit;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.UI.Tests;

/// <summary>
/// Issues #1206, #1207, #1213: the AI provider configuration page moved from the host into the
/// plugin (#1340) and keeps the shared form pattern — one label column, field-aligned actions,
/// no repeated title — and a provider icon with a monogram fallback.
/// </summary>
public sealed class AiProviderSettingsViewTests : IDisposable
{
    private readonly TestWorkspace workspace = new();

    public void Dispose() => workspace.Dispose();

    private AiProviderSettingsPageViewModel CreatePageViewModel() =>
        new(new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json")),
            new System.Collections.Generic.Dictionary<string, string?>());

    private static Window ShowView(Control content)
    {
        var window = new Window { Content = content, Width = 900, Height = 700 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return window;
    }

    [AvaloniaFact]
    public void PortSpinnerUpdatesTheProviderSettings()
    {
        using var viewModel = CreatePageViewModel();
        var window = ShowView(new AiProviderSettingsView(viewModel));
        try
        {
            var port = Assert.Single(window.GetVisualDescendants().OfType<NumericUpDownControl>());
            Assert.Equal(viewModel.AiProviderPort, port.Value);

            port.Value = 8080;
            Assert.Equal(8080, viewModel.AiProviderPort);

            viewModel.AiProviderPort = 11434;
            Assert.Equal(11434, port.Value);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void ProviderFormUsesTheHostOptionsSurface()
    {
        using var viewModel = CreatePageViewModel();
        var view = new AiProviderSettingsView(viewModel);
        var window = ShowView(view);
        try
        {
            var picker = Assert.IsType<ComboBox>(view.FindControl<ComboBox>("AiProviderComboBox"));
            var formContainers = picker.GetVisualAncestors().TakeWhile(ancestor => ancestor != view)
                .OfType<Border>();

            Assert.All(formContainers, border =>
                Assert.True(border.Background is null || border.Background.Opacity == 0));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AiSettingsRows_ShareOneLabelWidth()
    {
        using var viewModel = CreatePageViewModel();
        var window = ShowView(new AiProviderSettingsView(viewModel));
        try
        {
            var widths = SettingsRowLabelWidths(window);
            Assert.True(widths.Length >= 6, $"Expected the provider settings rows, found {widths.Length}.");
            Assert.All(widths, width => Assert.InRange(width, 187.5, 188.5));
            Assert.Single(widths.Distinct().ToArray());
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void AiSettingsLabels_CarryNoMarginHack()
    {
        using var viewModel = CreatePageViewModel();
        var window = ShowView(new AiProviderSettingsView(viewModel));
        try
        {
            var labels = window.GetVisualDescendants().OfType<TextBlock>()
                .Where(text => text.IsEffectivelyVisible)
                .ToArray();

            Assert.NotEmpty(labels);
            Assert.All(labels, label => Assert.Equal(new Thickness(0), label.Margin));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Actions_AlignWithTheFieldColumn()
    {
        using var viewModel = CreatePageViewModel();
        var window = ShowView(new AiProviderSettingsView(viewModel));
        try
        {
            var fields = window.GetVisualDescendants().OfType<ComboBox>()
                .Where(box => box.IsEffectivelyVisible)
                .ToArray();
            var checkBox = window.GetVisualDescendants().OfType<CheckBox>()
                .Single(box => box.IsEffectivelyVisible);
            var actions = window.GetVisualDescendants().OfType<WrapPanel>()
                .Last(panel => panel.GetVisualDescendants().OfType<Button>().Any());

            Assert.NotEmpty(fields);
            var fieldX = fields[0].TranslatePoint(default, window)!.Value.X;
            var checkX = checkBox.TranslatePoint(default, window)!.Value.X;
            var fieldRight = fields[0].TranslatePoint(new Point(fields[0].Bounds.Width, 0), window)!.Value.X;
            var actionsRight = actions.TranslatePoint(new Point(actions.Bounds.Width, 0), window)!.Value.X;

            Assert.InRange(checkX - fieldX, -1, 1);
            Assert.InRange(actionsRight - fieldRight, -1, 1);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("en", "OpenAI-compatible providers", "Detect", "Install", "Update", "Uninstall")]
    [InlineData("lt", "Su „OpenAI“ suderinami teikėjai", "Aptikti", "Įdiegti", "Atnaujinti", "Pašalinti")]
    public void OptionsTitleAndInstallationActionsAreLocalized(string culture, string title, string detect, string install, string update, string uninstall)
    {
        using var viewModel = CreatePageViewModel();
        var view = new AiProviderSettingsView(viewModel);
        var previousCulture = LocalizationService.Current.CurrentCulture;
        LocalizationService.Current.SetCulture(CultureInfo.GetCultureInfo(culture));
        var window = new Window { Content = view, Width = 410, Height = 620 };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        try
        {
            var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"));
            Assert.Equal(title, Assert.Single(plugin.Configurations).Title);

            var actions = new[] { "DetectProviderButton", "InstallProviderButton", "UpdateProviderButton", "UninstallProviderButton" }
                .Select(name => Assert.IsType<Button>(view.FindControl<Button>(name))).ToArray();
            Assert.All(actions, action => Assert.True(action.IsEffectivelyVisible));
            Assert.All(actions, action => Assert.True(action.IsEffectivelyEnabled));
            Assert.Equal(new[] { detect, install, update, uninstall }, actions.Select(action => action.Content as string));
            Assert.All(actions, action =>
            {
                var point = action.TranslatePoint(new Point(action.Bounds.Width, 0), window)!.Value;
                Assert.InRange(point.X, 0, window.ClientSize.Width);
            });

            viewModel.IsBusy = true;
            Assert.All(actions, action => Assert.False(action.IsEffectivelyEnabled));
            viewModel.IsBusy = false;

            viewModel.SelectedAiProvider = AiProviderCatalog.Find("custom");
            window.UpdateLayout();
            Assert.All(actions, action => Assert.False(action.IsEffectivelyVisible));
        }
        finally
        {
            window.Close();
            LocalizationService.Current.SetCulture(previousCulture);
        }
    }

    [AvaloniaFact]
    public async Task DetectProviderReportsManagedInstallationWithoutChangingConnection()
    {
        var plugin = new AiProviderPlugin(Path.Combine(workspace.Root, "provider.json"));
        var location = Directory.CreateDirectory(Path.Combine(plugin.ProviderInstallRoot, "ollama")).FullName;
        using var viewModel = new AiProviderSettingsPageViewModel(plugin, new Dictionary<string, string?>())
        {
            AiProviderAddress = "127.0.0.2",
            AiProviderPort = 12345,
            AiProviderApiKey = "test-key"
        };

        await viewModel.DetectProviderCommand.ExecuteAsync(null);

        Assert.Contains(location, viewModel.ProviderInstallStatus, StringComparison.Ordinal);
        Assert.Equal("127.0.0.2", viewModel.AiProviderAddress);
        Assert.Equal(12345, viewModel.AiProviderPort);
        Assert.Equal("test-key", viewModel.AiProviderApiKey);
    }

    [AvaloniaFact]
    public void ProviderPage_HasNoInPageTitleRepeatingTheBreadcrumb()
    {
        using var viewModel = CreatePageViewModel();
        var window = ShowView(new AiProviderSettingsView(viewModel));
        try
        {
            var header = LocalizationService.Current.Get(AiProviderPlugin.SettingsTitleKey);
            var duplicates = window.GetVisualDescendants().OfType<TextBlock>()
                .Where(text => text.IsEffectivelyVisible && text.Text == header)
                .ToArray();

            Assert.Empty(duplicates);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Picker_ShowsIconAndName_AndFallsBackToTheMonogram()
    {
        using var viewModel = CreatePageViewModel();
        var view = new AiProviderSettingsView(viewModel);
        var window = ShowView(view);
        try
        {
            var picker = Assert.IsType<ComboBox>(view.FindControl<ComboBox>("AiProviderComboBox"));
            Assert.Contains(Texts(picker), text => text == "Ollama");
            Assert.NotNull(Icon(picker));
            Assert.DoesNotContain("OL", Texts(picker));

            viewModel.SelectedAiProvider = viewModel.AiProviders.Single(provider => provider.Id == "custom");
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(Texts(picker), text => text == "Custom local OpenAI-compatible");
            Assert.Null(Icon(picker));
            Assert.Contains("AI", Texts(picker));

            picker.IsDropDownOpen = true;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var rows = picker.GetRealizedContainers().OfType<ComboBoxItem>().ToList();
            Assert.NotEmpty(rows);
            var headerRows = rows.Where(row => row.DataContext is SelectionSectionHeader).ToList();
            Assert.NotEmpty(headerRows);
            Assert.All(headerRows, row =>
            {
                Assert.False(row.IsEnabled);
                Assert.False(row.Focusable);
            });
            var providerRows = rows.Where(row => row.DataContext is AiProviderChoice).ToList();
            Assert.NotEmpty(providerRows);
            Assert.All(providerRows, row =>
            {
                var choice = Assert.IsType<AiProviderChoice>(row.DataContext);
                Assert.Contains(Texts(row), text => text == choice.Name);
                if (choice.IconKey is null)
                {
                    Assert.Null(Icon(row));
                    Assert.Contains(choice.Monogram, Texts(row));
                }
                else
                {
                    Assert.NotNull(Icon(row));
                    Assert.DoesNotContain(choice.Monogram, Texts(row));
                }
            });

            picker.ScrollIntoView(viewModel.AiProviders[^1]);
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var customRow = picker.GetRealizedContainers().OfType<ComboBoxItem>()
                .Single(row => row.DataContext is AiProviderChoice { Id: "custom" });
            Assert.Contains(Texts(customRow), text => text == "Custom local OpenAI-compatible");
            Assert.Null(Icon(customRow));
            Assert.Contains("AI", Texts(customRow));

            viewModel.AiProviders.Clear();
            viewModel.AiProviders.Add(new AiProviderChoice(
                "missing", "Missing", "http", "127.0.0.1", 9, null, false,
                IconKey: "llm-backend:missing", Monogram: "ZZ"));
            viewModel.SelectedAiProvider = viewModel.AiProviders[0];
            picker.IsDropDownOpen = false;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(Texts(picker), text => text == "Missing");
            Assert.Contains(Texts(picker), text => text == "ZZ");
            Assert.Null(Icon(picker));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void CloudProviderRows_ShowPackagedIconInsteadOfMonogram()
    {
        using var viewModel = CreatePageViewModel();
        var view = new AiProviderSettingsView(viewModel);
        var window = ShowView(view);
        try
        {
            viewModel.SelectedAiProvider = viewModel.AiProviders.Single(provider => provider.Id == "openai");
            var picker = Assert.IsType<ComboBox>(view.FindControl<ComboBox>("AiProviderComboBox"));
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();

            Assert.Contains(Texts(picker), text => text == "OpenAI");
            Assert.NotNull(Icon(picker));
            Assert.DoesNotContain("OA", Texts(picker));

            picker.IsDropDownOpen = true;
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            picker.ScrollIntoView(viewModel.SelectedAiProvider);
            window.UpdateLayout();
            Dispatcher.UIThread.RunJobs();
            var openaiRow = picker.GetRealizedContainers().OfType<ComboBoxItem>()
                .Single(row => row.DataContext is AiProviderChoice { Id: "openai" });
            Assert.NotNull(Icon(openaiRow));
            Assert.Contains(Texts(openaiRow), text => text == "OpenAI");
            Assert.DoesNotContain("OA", Texts(openaiRow));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaTheory]
    [InlineData("en", "Local servers", "Cloud providers", "Others")]
    [InlineData("lt", "Vietiniai serveriai", "Debesų teikėjai", "Kita")]
    public void Picker_GroupsProvidersIntoLocalizedSections(string culture, string localServers,
        string cloudProviders, string others)
    {
        var previousCulture = LocalizationService.Current.CurrentCulture;
        LocalizationService.Current.SetCulture(CultureInfo.GetCultureInfo(culture));
        try
        {
            using var viewModel = CreatePageViewModel();
            var view = new AiProviderSettingsView(viewModel);
            var window = ShowView(view);
            try
            {
                var picker = Assert.IsType<ComboBox>(view.FindControl<ComboBox>("AiProviderComboBox"));
                Assert.Equal(new[] { localServers, cloudProviders, others }, viewModel.AiProviderItems
                    .OfType<SelectionSectionHeader>().Select(header => header.Label));
                var localCount = AiProviderCatalog.Providers.Count(provider =>
                    provider.Section == AiProviderSection.LocalServers);
                Assert.Equal(localCount, viewModel.AiProviderItems
                    .Skip(1).TakeWhile(item => item is AiProviderChoice).Count());
                var cloudHeader = viewModel.AiProviderItems.OfType<SelectionSectionHeader>()
                    .Single(header => header.Label == cloudProviders);
                Assert.Equal(cloudHeader, viewModel.AiProviderItems[1 + localCount]);
                Assert.IsType<SelectionSectionHeader>(viewModel.AiProviderItems[^2]);
                Assert.Equal("custom", Assert.IsType<AiProviderChoice>(viewModel.AiProviderItems[^1]).Id);

                picker.IsDropDownOpen = true;
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                var topHeaderRows = picker.GetRealizedContainers().OfType<ComboBoxItem>()
                    .Where(row => row.DataContext is SelectionSectionHeader).ToList();
                Assert.Contains(topHeaderRows, row =>
                    Assert.IsType<SelectionSectionHeader>(row.DataContext).Label == localServers);
                Assert.All(topHeaderRows, row =>
                {
                    Assert.False(row.IsEnabled);
                    Assert.False(row.Focusable);
                });

                picker.ScrollIntoView(cloudHeader);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                var cloudHeaderRows = picker.GetRealizedContainers().OfType<ComboBoxItem>()
                    .Where(row => row.DataContext is SelectionSectionHeader).ToList();
                Assert.Contains(cloudHeaderRows, row =>
                    Assert.IsType<SelectionSectionHeader>(row.DataContext).Label == cloudProviders);

                picker.ScrollIntoView(viewModel.AiProviderItems[^2]);
                window.UpdateLayout();
                Dispatcher.UIThread.RunJobs();
                var bottomHeaderRows = picker.GetRealizedContainers().OfType<ComboBoxItem>()
                    .Where(row => row.DataContext is SelectionSectionHeader).ToList();
                Assert.Contains(bottomHeaderRows, row =>
                    Assert.IsType<SelectionSectionHeader>(row.DataContext).Label == others);
            }
            finally
            {
                window.Close();
            }
        }
        finally
        {
            LocalizationService.Current.SetCulture(previousCulture);
        }
    }

    private static IEnumerable<string?> Texts(Control root) =>
        root.GetVisualDescendants().OfType<TextBlock>().Where(block => block.IsEffectivelyVisible)
            .Select(block => block.Text);

    private static Bitmap? Icon(Control root) =>
        root.GetVisualDescendants().OfType<Image>().Select(image => image.Source).OfType<Bitmap>().FirstOrDefault();

    private static double[] SettingsRowLabelWidths(Visual scope) =>
        scope.GetVisualDescendants().OfType<Grid>()
            .Where(grid => grid.IsEffectivelyVisible
                && !grid.GetVisualAncestors().OfType<ComboBox>().Any()
                && grid.ColumnDefinitions.Count >= 2
                && grid.GetVisualChildren().FirstOrDefault() is TextBlock label
                && label.VerticalAlignment == VerticalAlignment.Center)
            .Select(grid => grid.ColumnDefinitions[0].ActualWidth)
            .ToArray();

}
