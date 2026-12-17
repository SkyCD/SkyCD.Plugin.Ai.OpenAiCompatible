# Cloud provider catalog

Cloud presets live in one declarative file:

`src/SkyCD.Plugin.Ai.OpenAiCompatible/Sources/Cloud/cloud-providers.json`

The file is embedded in the plugin as
`SkyCD.Plugin.Ai.OpenAiCompatible.Sources.Cloud.cloud-providers.json` and loaded by
`CloudProviderCatalog`. The settings page builds the **Cloud providers** picker section from
this list, so adding or removing a cloud service does not require UI code.

## Adding or removing a provider

1. Edit `cloud-providers.json`.
2. Add or remove an entry in the `providers` array. Keep the array in the order users should see.
3. Add a matching icon name from the bundled
   [Lobe Icons](https://github.com/lobehub/lobe-icons) package (the PNG file name without
   `.png`). The package is referenced as `SkyCD.Resource.Icons.Lobe`.
4. Run `dotnet build SkyCD.Plugin.Ai.OpenAiCompatible.slnx -c Release` and
   `dotnet test SkyCD.Plugin.Ai.OpenAiCompatible.slnx -c Release --no-build`.

To remove a provider, delete its JSON entry. To disable the whole section, remove every cloud
entry; the picker omits empty sections automatically.

## Schema

```json
{
  "schemaVersion": 1,
  "providers": [
    {
      "id": "openai",
      "name": "OpenAI",
      "address": "api.openai.com",
      "basePath": "/v1",
      "defaultModel": "gpt-4.1-mini",
      "apiKeyHelpUrl": "https://platform.openai.com/api-keys",
      "icon": "openai",
      "monogram": "OA"
    }
  ]
}
```

| Field | Required | Description |
| --- | --- | --- |
| `schemaVersion` | yes | Must be `1`. |
| `providers` | yes | Array of provider entries. It may be empty to hide the Cloud providers section. |
| `id` | yes | Stable identifier: lowercase letters, digits and single hyphens, unique across all providers. |
| `name` | yes | Picker label, up to 100 characters. |
| `protocol` | no | Defaults to `https`; cloud entries must use `https`. |
| `address` | yes | Host name only: no scheme, port, path, spaces or leading/trailing dot. |
| `port` | no | Defaults to `443`. Must be a valid HTTPS port; `80` is rejected. |
| `basePath` | yes | Absolute API prefix used for chat completions and model listing, for example `/v1` or `/openai/v1`. A trailing slash is trimmed. |
| `defaultModel` | yes | Model prefilled when the provider is selected. |
| `apiKeyHelpUrl` | yes | Absolute HTTP(S) page explaining how to obtain an API key. |
| `icon` | yes | Lobe Icons asset name without extension, for example `openai` or `claude-color`. |
| `monogram` | yes | One to three letters shown if the icon cannot load. |
| `modelsPath` | no | Absolute model-list path when it differs from `{basePath}/models`, for example `/v1/models` for DeepInfra. |
| `apiKeyHeader` | no | Header used to send the API key. Defaults to `Authorization`. Azure OpenAI uses `api-key`. |
| `apiKeyPrefix` | no | Prefix placed before the key. Defaults to `"Bearer "`; use `""` for headers that take the raw key. |
| `headers` | no | Object of additional static request headers, for example `anthropic-version`. Reserved headers (`Accept`, `Authorization`, `Content-Length`, `Content-Type`, `Host`) and the configured API key header cannot be overridden. |

The loader validates the schema and rejects duplicate or malformed entries so a broken edit fails
loudly at build/test time instead of producing a broken settings page.

## Endpoints and authentication

Selecting a cloud provider prefills protocol, address, port, base path, default model and the API
key help link. The read-only **Endpoint** field shows the resulting base URL.

- Chat completions are sent to `{protocol}://{address}:{port}{basePath}/chat/completions`.
- Models are listed from `{protocol}://{address}:{port}{modelsPath}`, or
  `{basePath}/models` when `modelsPath` is absent.
- The API key is sent using `apiKeyHeader` and `apiKeyPrefix`, plus any static `headers`.
- Base paths are catalog data rather than separate persisted settings, so existing configuration
  files remain compatible.

Cloud presets set `DiscoverModelsDynamically`: the static model list is omitted. After a provider
or API key/address is committed, the plugin loads the provider's models automatically when an API
key is present. Without a key, the status line asks for one and no request is made. The **↻**
button forces a fresh request; **Check connection** always bypasses the cache.

Model lists are cached per client for five minutes (up to 32 entries). Cache keys include provider,
protocol, address, port, model endpoint and a SHA-256 hash of the API key, so changing credentials
or destination invalidates the entry. Failed requests are not cached.

## Included providers

The catalog covers widely used OpenAI-compatible cloud services:

OpenAI, Azure OpenAI, Anthropic, Google Gemini, Alibaba Cloud Qwen, Xiaomi MiMo, xAI, Mistral AI,
Groq, Together AI, DeepSeek, OpenRouter, Cerebras, Fireworks AI, SambaNova Cloud, Moonshot Kimi,
Z.AI, SiliconFlow, Novita AI, Nebius Token Factory, DeepInfra and Cohere.

CodeRabbit is intentionally excluded: its public API is a code-review service, not an
OpenAI-compatible chat inference endpoint.

Icons come from Lobe Icons through `SkyCD.Resource.Icons.Lobe`. The package's license and
third-party notices ship with the plugin as `LobeIcons.LICENSE.txt` and
`LobeIcons.NOTICE.txt`.
