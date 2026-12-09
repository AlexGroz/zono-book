using System.Text.Json;
using System.Text.Json.Serialization;
using Zono.Domain.Ordering;

namespace Zono.Api.Serialization;

/// <summary>
/// Формат идентификатора на проводе - плоская строка, а не {"value": "..."}.
/// Тип остаётся строгим внутри приложения, а представление контролирует граница.
/// </summary>
public sealed class OrderIdJsonConverter : JsonConverter<OrderId>
{
    public override OrderId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        var value = reader.GetString();
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new JsonException("Order id must be a non-empty string.");
        }

        return OrderId.Parse(value);
    }

    public override void Write(Utf8JsonWriter writer, OrderId value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}
