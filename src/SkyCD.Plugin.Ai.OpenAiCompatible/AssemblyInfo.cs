using SkyCD.Runtime.Environments.Providers.Python;
using SkyCD.SDK.Attributes;

[assembly: PluginId("skycd.ai-provider")]
[assembly: MinHostVersion("3.0.0")]
[assembly: SkyCD.Runtime.Environments.Attributes.RequiresRuntimeAttribute(typeof(PythonRuntimeProvider))]
