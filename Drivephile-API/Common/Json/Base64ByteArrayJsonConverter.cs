using System.Text.Json;
using System.Text.Json.Serialization;

namespace Drivephile_API.Common.Json
{
    /// <summary>
    /// Custom JSON converter that deserializes base64-encoded strings to byte arrays.
    /// This allows the frontend to send cryptographic keys as base64 strings instead of byte arrays.
    /// </summary>
    public class Base64ByteArrayJsonConverter : JsonConverter<byte[]>
    {
        public override byte[] Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null)
            {
                return null;
            }

            if (reader.TokenType != JsonTokenType.String)
            {
                throw new JsonException($"Unexpected token {reader.TokenType} when parsing byte array. Expected String.");
            }

            var str = reader.GetString();
            if (string.IsNullOrEmpty(str))
            {
                return Array.Empty<byte>();
            }

            try
            {
                // Convert URL-safe Base64 to standard Base64
                var standardBase64 = str.Replace('_', '/').Replace('-', '+');

                // Add padding if needed
                int padding = standardBase64.Length % 4;
                if (padding > 0)
                {
                    standardBase64 = standardBase64.PadRight(standardBase64.Length + (4 - padding), '=');
                }

                return Convert.FromBase64String(standardBase64);
            }
            catch (FormatException ex)
            {
                throw new JsonException($"Invalid base64 string: {ex.Message}", ex);
            }
        }

        public override void Write(Utf8JsonWriter writer, byte[] value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
            }
            else
            {
                writer.WriteStringValue(Convert.ToBase64String(value));
            }
        }
    }
}
