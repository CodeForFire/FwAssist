using System.Text.Json.Serialization;
using FwAssist.AppLogic.Services.Documents;
using FwAssist.AppLogic.Services.Map;

namespace FwAssist.AppLogic.Services;

/// <summary>
/// How what <see cref="JsonFileStore{T}"/> keeps is read and written, generated at build time: the
/// web app is trimmed, and reflection would find the properties of these types gone.
/// </summary>
[JsonSerializable(typeof(RegionPackInfo))]
[JsonSerializable(typeof(ShareIndex))]
internal sealed partial class JsonFileContext : JsonSerializerContext;
