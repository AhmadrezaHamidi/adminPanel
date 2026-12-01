// نسخهٔ اصلی از بستهٔ OmidBank.Common 0.0.14-order.1 (AdminPanelMicroservice/nupkgs قبلی) برگردانده شد.
using Google.Protobuf;
using Google.Protobuf.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OmidBank.Common.Models.Cryptography;

namespace OmidBank.Common.Observability.Grpc;

internal static class GrpcProtobufMapper
{
    private static readonly JsonParser Parser = new(JsonParser.Settings.Default.WithIgnoreUnknownFields(true));
    private static readonly JsonFormatter Formatter = JsonFormatter.Default;
    private static readonly string[] KeyFieldNames = ["encrypted_key", "encryptedKey", "EncryptedKey"];
    private static readonly string[] DataFieldNames = ["encrypted_data", "encryptedData", "EncryptedData"];

    public static object ToLogBody(object? message)
    {
        var json = ToJson(message);
        if (json.Length > 2_000_000)
            return new { IsTruncated = true, Length = json.Length, Value = json[..2_000_000] };

        try
        {
            return JToken.Parse(json);
        }
        catch (JsonException)
        {
            return json;
        }
    }

    public static string ToJson(object? message) => message switch
    {
        null => string.Empty,
        IMessage protobuf => Formatter.Format(protobuf),
        _ => JsonConvert.SerializeObject(message)
    };

    public static T Parse<T>(string json) where T : class
    {
        if (typeof(IMessage).IsAssignableFrom(typeof(T)))
            return (T)Parser.Parse(json, CreateMessage(typeof(T)).Descriptor);

        return JsonConvert.DeserializeObject<T>(json)
               ?? throw new InvalidOperationException($"Unable to deserialize gRPC payload as {typeof(T).Name}.");
    }

    public static T CreateMessage<T>() where T : class => (T)CreateMessage(typeof(T));

    public static bool TryGetEnvelope(object message, out EncryptionDataModel envelope)
    {
        envelope = null!;
        if (message is not IMessage protobuf) return false;

        var key = ReadString(protobuf, KeyFieldNames);
        var data = ReadString(protobuf, DataFieldNames);
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(data)) return false;

        envelope = new EncryptionDataModel { EncryptedKey = key, EncryptedData = data };
        return true;
    }

    public static void SetEnvelope(IMessage message, string encryptedData, string? encryptedKey = null)
    {
        WriteString(message, DataFieldNames, encryptedData);
        if (!string.IsNullOrWhiteSpace(encryptedKey))
            WriteString(message, KeyFieldNames, encryptedKey);
    }

    private static IMessage CreateMessage(Type type) =>
        Activator.CreateInstance(type) as IMessage
        ?? throw new InvalidOperationException($"{type.Name} is not a protobuf message.");

    private static string? ReadString(IMessage message, string[] names) =>
        FindStringField(message.Descriptor, names)?.Accessor.GetValue(message) as string;

    private static void WriteString(IMessage message, string[] names, string value) =>
        (FindStringField(message.Descriptor, names)
         ?? throw new InvalidOperationException($"Protobuf message {message.Descriptor.Name} missing {names[0]}."))
        .Accessor.SetValue(message, value);

    private static FieldDescriptor? FindStringField(MessageDescriptor descriptor, string[] names) =>
        descriptor.Fields.InDeclarationOrder().FirstOrDefault(field =>
            field.FieldType == FieldType.String
            && names.Any(name => field.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                                 || field.JsonName.Equals(name, StringComparison.OrdinalIgnoreCase)));
}
