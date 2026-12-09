using System.Globalization;
using System.Runtime.Serialization.Json;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace MaterialLib
{
    // The game's JSON material form; BGSM files may add a TruePBR object.
    public static class MaterialJson
    {
        public static void Write(Stream output, BaseMaterialFile material)
        {
            var currentCulture = Thread.CurrentThread.CurrentCulture;
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            JsonObject root;
            try
            {
                using var vanilla = new MemoryStream();
                var serializer = new DataContractJsonSerializer(material.GetType(), new DataContractJsonSerializerSettings { UseSimpleDictionaryFormat = true });
                serializer.WriteObject(vanilla, material);
                root = JsonNode.Parse(vanilla.ToArray())!.AsObject();
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = currentCulture;
            }

            if (material is BGSM { TruePBR: { } section })
                root[TruePbrJson.Key] = TruePbrJson.Write(section);

            // No BOM: the game reads a file as JSON only when its first byte is '{'.
            // The game turns a lone backslash into '/', so '/' must not be escaped.
            using var writer = new Utf8JsonWriter(output, new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
            root.WriteTo(writer);
        }

        // Throws a FormatException that says what is wrong and where.
        public static BaseMaterialFile Read(Stream input, Type type, ICollection<string>? unknownKeys = null)
        {
            using var buffer = new MemoryStream();
            input.CopyTo(buffer);
            var bytes = buffer.ToArray();

            JsonNode? root;
            try
            {
                root = JsonNode.Parse(bytes);
            }
            catch (JsonException e)
            {
                throw new FormatException($"JSON syntax error at line {e.LineNumber + 1}, column {e.BytePositionInLine + 1}.", e);
            }

            BaseMaterialFile material;
            try
            {
                material = (BaseMaterialFile)new DataContractJsonSerializer(type).ReadObject(new MemoryStream(bytes))!;
            }
            catch (Exception e) when (e is not FormatException)
            {
                throw new FormatException($"The vanilla material keys cannot be read: {e.Message}", e);
            }

            if (material is BGSM bgsm && root is JsonObject rootObject && TruePbrJson.TryFind(rootObject, out var node))
                bgsm.TruePBR = TruePbrJson.Read(node, bgsm, unknownKeys);

            return material;
        }
    }
}
