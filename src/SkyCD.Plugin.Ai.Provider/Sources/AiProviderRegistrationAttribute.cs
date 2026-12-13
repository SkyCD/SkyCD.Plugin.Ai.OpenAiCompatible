using System;

namespace SkyCD.Plugin.Ai.Provider.Sources;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class AiProviderRegistrationAttribute(int order) : Attribute
{
    public int Order { get; } = order;
}
