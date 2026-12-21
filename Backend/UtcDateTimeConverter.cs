using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
namespace BookUs.Backend;
// SQL Server datetime2 has no Kind metadata; timestamps in this model are UTC.
public sealed class UtcDateTimeConverter:JsonConverter<DateTime>
{
    public override DateTime Read(ref Utf8JsonReader reader,Type type,JsonSerializerOptions options)=>reader.GetDateTime().ToUniversalTime();
    public override void Write(Utf8JsonWriter writer,DateTime value,JsonSerializerOptions options)=>writer.WriteStringValue(
        (value.Kind==DateTimeKind.Unspecified?DateTime.SpecifyKind(value,DateTimeKind.Utc):value.ToUniversalTime()).ToString("O",CultureInfo.InvariantCulture));
}
