using System;

namespace SkyCD.Plugin.Ai.OpenAiCompatible.Sources;

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
internal sealed class AiProviderRegistrationAttribute(int order) : Attribute
{
    public int Order { get; } = order;
}
