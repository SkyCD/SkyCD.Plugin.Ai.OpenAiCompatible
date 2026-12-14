using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using DryIoc;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

internal static class AiProviderContainer
{
    private static readonly IContainer Container = CreateContainer();

    public static IReadOnlyList<IAiProvider> Providers { get; } =
        Array.AsReadOnly(Container.ResolveMany<IAiProvider>().ToArray());

    private static IContainer CreateContainer()
    {
        var container = new Container();
        var registrations = typeof(IAiProvider).Assembly.GetTypes()
            .Select(type => (Type: type, Registration: type.GetCustomAttribute<AiProviderRegistrationAttribute>()))
            .Where(item => item.Registration is not null)
            .OrderBy(item => item.Registration!.Order)
            .ThenBy(item => item.Type.FullName, StringComparer.Ordinal);
        foreach (var registration in registrations)
        {
            container.Register(typeof(IAiProvider), registration.Type, Reuse.Singleton);
        }

        return container;
    }
}
