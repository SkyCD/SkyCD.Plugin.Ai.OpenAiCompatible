using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Markup.Xaml.Styling;
using SkyCD.App.Icons;
using SkyCD.Presentation.ViewModels;
using SkyCD.UI.Styles;
using SkyCD.UI.Localization;
using SkyCD.SDK.Localization;

[assembly: AvaloniaTestApplication(typeof(SkyCD.Plugin.Ai.OpenAiCompatible.UI.Tests.TestAppBuilder))]

namespace SkyCD.Plugin.Ai.OpenAiCompatible.UI.Tests;

public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<TestApplication>().UseHeadless(new AvaloniaHeadlessPlatformOptions());

    // Mirrors src/SkyCD.App/App.axaml so templated controls realize their item containers and
    // DynamicResource lookups see the same SimpleTheme, design tokens and style dictionaries.
    private sealed class TestApplication : Application
    {
        public override void Initialize()
        {
            // The desktop host registers pack keys before any icon picker opens. The headless
            // host has to do the same, or the status picker searches an empty catalog.
            StatusIconCatalog.RegisterKeys(StatusIconResolver.GetAllKeys());

            var assembly = typeof(AiProviderTranslations).Assembly;
            var catalogs = new EmbeddedTranslationCatalog[]
            {
                new(assembly, "SkyCD.Plugin.Ai.OpenAiCompatible.Translations.")
            };

            // The host moved TranslationCatalogRegistration into internal SkyCD.Core code
            // (SkyCD#3060), so the test suite joins the embedded catalogs the same way inline.
            LocalizationService.Current.Register(
                TranslationNamespace.FromAssemblyName(assembly.GetName().Name, "skycd.ai-provider"),
                culture =>
                {
                    var documents = catalogs.Select(catalog => catalog.GetCatalog(culture)).OfType<string>().ToArray();
                    return documents.Length == 0 ? null : string.Join("\n", documents);
                });

            Styles.Add(new SkyCdTheme());
            foreach (var style in new[] { "TreeViewStyles", "MenuStyles" })
            {
                var uri = new Uri($"avares://SkyCD.App/Styles/{style}.axaml");
                Styles.Add(new StyleInclude(uri) { Source = uri });
            }
        }
    }
}
