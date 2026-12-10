using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace RadiologyHis.Api.Converters;

// System.Text.Json only gained DateOnly support in .NET 8, and this project targets
// net7.0, so workflow bodies ("visitDate": "2026-09-14") need an explicit converter.
// The format matches every other date we send over the wire: yyyy-MM-dd.
public sealed class DateOnlyJsonConverter : JsonConverter<DateOnly>
{
    private const string Format = "yyyy-MM-dd";

    public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException($"Expected a string for {typeToConvert.Name}.");

        var text = reader.GetString();
        if (!DateOnly.TryParseExact(text, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var value))
            throw new JsonException($"Expected a date in the format {Format}.");

        return value;
    }

    public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString(Format, CultureInfo.InvariantCulture));
}
