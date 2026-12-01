using System.Text.Json;
using System.Text.Json.Serialization;

namespace VeterinaryClinic.Contracts.Appointments;

/// <summary>
/// Читает местное время приёма с точностью до микросекунд.
/// </summary>
internal class AppointmentTimeJsonConverter : JsonConverter<DateTime>
{
    private const string ErrorMessage =
        "Укажите дату и время приёма без смещения UTC и не более чем с шестью знаками после точки.";

    /// <inheritdoc />
    public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException(ErrorMessage);
        }

        var text = reader.GetString()!;
        var fractionSeparator = text.IndexOf('.');
        if (!text.Contains('T') || (fractionSeparator >= 0 && text.Length - fractionSeparator - 1 > 6)
            || !reader.TryGetDateTime(out var startsAt) || startsAt.Kind != DateTimeKind.Unspecified)
        {
            throw new JsonException(ErrorMessage);
        }

        return startsAt;
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value);
    }
}
