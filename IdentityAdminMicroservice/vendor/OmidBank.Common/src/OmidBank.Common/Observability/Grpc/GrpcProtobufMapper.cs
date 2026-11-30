using Google.Protobuf;
using Google.Protobuf.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using OmidBank.Common.Models.Cryptography;
using OmidBank.Common.Observability.Middlewares;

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
        if (json.Length > MiddlewareUtility.MaxBodyLength)
        {
            return new
            {
                IsTruncated = true,
                Length = json.Length,
                Value = json[..MiddlewareUtility.MaxBodyLength]
            };
        }

        try
        {
            return JToken.Parse(json);
        }
        catch (JsonException)
        {
            return json;
        }
    }

    public static string ToJson(object? message)
    {
        if (message is null)
            return string.Empty;

        if (message is IMessage protobuf)
            return Formatter.Format(protobuf);

        return JsonConvert.SerializeObject(message);
    }

    public static T Parse<T>(string json) where T : class
    {
        if (typeof(IMessage).IsAssignableFrom(typeof(T)))
        {
            var template = CreateMessage(typeof(T));
            return (T)Parser.Parse(json, template.Descriptor);
        }

        return JsonConvert.DeserializeObject<T>(json)
               ?? throw new InvalidOperationException($"Unable to deserialize gRPC payload as {typeof(T).Name}.");
    }

    public static T CreateMessage<T>() where T : class => (T)(object)CreateMessage(typeof(T));

    public static bool TryGetEnvelope(object message, out EncryptionDataModel envelope)
    {
        envelope = null!;
        if (message is not IMessage protobuf)
            return false;

        var key = ReadString(protobuf, KeyFieldNames);
        var data = ReadString(protobuf, DataFieldNames);
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(data))
            return false;

        envelope = new EncryptionDataModel
        {
            EncryptedKey = key,
            EncryptedData = data
        };
        return true;
    }

    public static void SetEnvelope(IMessage message, string encryptedData, string? encryptedKey = null)
    {
        WriteString(message, DataFieldNames, encryptedData);
        if (!string.IsNullOrWhiteSpace(encryptedKey))
            WriteString(message, KeyFieldNames, encryptedKey);
    }

    private static IMessage CreateMessage(Type type)
    {
        if (Activator.CreateInstance(type) is IMessage message)
            return message;

        throw new InvalidOperationException($"{type.Name} is not a protobuf message.");
    }

    private static string? ReadString(IMessage message, string[] names)
    {
        var field = FindStringField(message.Descriptor, names);
        return field?.Accessor.GetValue(message) as string;
    }

    private static void WriteString(IMessage message, string[] names, string value)
    {
        var field = FindStringField(message.Descriptor, names)
                    ?? throw new InvalidOperationException($"Protobuf message {message.Descriptor.Name} missing {names[0]}.");
        field.Accessor.SetValue(message, value);
    }

    private static FieldDescriptor? FindStringField(MessageDescriptor descriptor, string[] names) =>
        descriptor.Fields.InDeclarationOrder().FirstOrDefault(field =>
            field.FieldType == FieldType.String
            && names.Any(name =>
                field.Name.Equals(name, StringComparison.OrdinalIgnoreCase)
                || field.JsonName.Equals(name, StringComparison.OrdinalIgnoreCase)));
}
