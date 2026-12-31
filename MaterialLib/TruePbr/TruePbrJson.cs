using System.Text.Json;
using System.Text.Json.Nodes;

namespace MaterialLib
{
    // The TruePBR object of a JSON BGSM; key names follow the schema tables.
    public static class TruePbrJson
    {
        public const string Key = "TruePBR";

        private sealed record CommonKey(string Name, Func<TruePbrCommon, JsonNode> Write, Action<TruePbrCommon, JsonNode?, string> Read);

        private static readonly CommonKey[] CommonKeys =
        [
            new("tileU", c => c.TileU, (c, n, p) => c.TileU = Bool(n, p)),
            new("tileV", c => c.TileV, (c, n, p) => c.TileV = Bool(n, p)),
            new("uvOffset", c => Floats(c.UvOffset), (c, n, p) => c.UvOffset = Floats(n, 2, p)),
            new("uvScale", c => Floats(c.UvScale), (c, n, p) => c.UvScale = Floats(n, 2, p)),
            new("alpha", c => c.Alpha, (c, n, p) => c.Alpha = Number(n, p)),
            new("alphaBlendMode", c => BaseMaterialFile.AlphaBlendModeName(c.AlphaBlendMode), (c, n, p) => c.AlphaBlendMode = BlendMode(n, p)),
            new("alphaTest", c => c.AlphaTest, (c, n, p) => c.AlphaTest = Bool(n, p)),
            new("alphaTestRef", c => c.AlphaTestRef, (c, n, p) => c.AlphaTestRef = (byte)Integer(n, 255, p)),
            new("refraction", c => c.Refraction, (c, n, p) => c.Refraction = Bool(n, p)),
            new("refractionFalloff", c => c.RefractionFalloff, (c, n, p) => c.RefractionFalloff = Bool(n, p)),
            new("refractionPower", c => c.RefractionPower, (c, n, p) => c.RefractionPower = Number(n, p)),
            new("modelSpaceNormals", c => c.ModelSpaceNormals, (c, n, p) => c.ModelSpaceNormals = Bool(n, p)),
            new("emissive", c => c.Emissive, (c, n, p) => c.Emissive = Bool(n, p)),
            new("emissiveColor", c => Floats(c.EmissiveColor), (c, n, p) => c.EmissiveColor = Floats(n, 3, p)),
            new("emissiveScale", c => c.EmissiveScale, (c, n, p) => c.EmissiveScale = Number(n, p)),
            new("externalEmittance", c => c.ExternalEmittance, (c, n, p) => c.ExternalEmittance = Bool(n, p)),
        ];

        private static readonly BaseMaterialFile.AlphaBlendModeType[] BlendModes =
        [
            BaseMaterialFile.AlphaBlendModeType.None,
            BaseMaterialFile.AlphaBlendModeType.Standard,
            BaseMaterialFile.AlphaBlendModeType.Additive,
            BaseMaterialFile.AlphaBlendModeType.Multiplicative,
        ];

        // The game ignores the key; matching it in any case keeps a misspelled one from passing as vanilla.
        public static bool TryFind(JsonObject root, out JsonNode? node)
        {
            var entry = root.FirstOrDefault(e => string.Equals(e.Key, Key, StringComparison.OrdinalIgnoreCase));
            node = entry.Value;
            return entry.Key != null;
        }

        public static JsonObject Write(TruePbrSection section)
        {
            var common = new JsonObject();
            foreach (var key in CommonKeys)
                common[key.Name] = key.Write(section.Common);

            var textures = new JsonObject();
            foreach (var slot in TruePbrSchema.Textures)
                textures[slot.Name] = section.Textures[slot.Index];

            var features = new JsonObject();
            foreach (var feature in TruePbrSchema.Features)
                features[feature.Name] = section.HasFeature(feature);

            var parameters = new JsonObject();
            foreach (var parameter in TruePbrSchema.Parameters)
            {
                var values = section.Parameters.AsSpan(parameter.Index, parameter.Count);
                Group(parameters, parameter.Group)[parameter.Name] = parameter.Count == 1 ? values[0] : Floats(values.ToArray());
                if (parameter.Name == "fuzzRoughness")
                    parameters[TruePbrSchema.FuzzRoughnessTexture] = section.FuzzRoughnessTexture;
            }

            return new JsonObject
            {
                ["version"] = section.Version,
                ["common"] = common,
                ["textures"] = textures,
                ["features"] = features,
                ["parameters"] = parameters,
            };
        }

        // Absent keys keep the vanilla values; a wrong type throws a FormatException naming the key.
        public static TruePbrSection Read(JsonNode? node, BGSM vanilla, ICollection<string>? unknownKeys = null)
        {
            var section = TruePbrSection.FromMaterial(vanilla);
            foreach (var (name, value) in Object(node, Key))
            {
                var path = $"{Key}.{name}";
                switch (name)
                {
                    case "version":
                        section.Version = (uint)Integer(value, uint.MaxValue, path);
                        break;
                    case "common":
                        foreach (var (key, child) in Object(value, path))
                        {
                            var match = CommonKeys.FirstOrDefault(k => k.Name == key);
                            if (match == null)
                                unknownKeys?.Add($"{path}.{key}");
                            else
                                match.Read(section.Common, child, $"{path}.{key}");
                        }
                        break;
                    case "textures":
                        var textures = Object(value, path).ToList();
                        // The vanilla palette colors the vanilla base color alone.
                        if (textures.Any(t => t.Key == "baseColor"))
                            section.Textures[7] = "";
                        foreach (var (key, child) in textures)
                        {
                            var slot = TruePbrSchema.Textures.FirstOrDefault(s => s.Name == key);
                            if (slot == null)
                                unknownKeys?.Add($"{path}.{key}");
                            else
                                section.Textures[slot.Index] = String(child, $"{path}.{key}");
                        }
                        break;
                    case "features":
                        foreach (var (key, child) in Object(value, path))
                        {
                            var feature = TruePbrSchema.Features.FirstOrDefault(f => f.Name == key);
                            if (feature == null)
                                unknownKeys?.Add($"{path}.{key}");
                            else
                                section.SetFeature(feature, Bool(child, $"{path}.{key}"));
                        }
                        break;
                    case "parameters":
                        ReadParameters(section, Object(value, path), "", path, unknownKeys);
                        break;
                    default:
                        unknownKeys?.Add(path);
                        break;
                }
            }

            return section;
        }

        private static void ReadParameters(TruePbrSection section, JsonObject node, string group, string path, ICollection<string>? unknownKeys)
        {
            foreach (var (key, child) in node)
            {
                var childPath = $"{path}.{key}";
                var parameter = TruePbrSchema.Parameters.FirstOrDefault(p => p.Group == group && p.Name == key);
                if (parameter != null)
                    (parameter.Count == 1 ? [Number(child, childPath)] : Floats(child, parameter.Count, childPath)).CopyTo(section.Parameters, parameter.Index);
                else if (group.Length == 0 && key == TruePbrSchema.FuzzRoughnessTexture)
                    section.FuzzRoughnessTexture = Bool(child, childPath);
                else if (group.Length == 0 && TruePbrSchema.Parameters.Any(p => p.Group == key))
                    ReadParameters(section, Object(child, childPath), key, childPath, unknownKeys);
                else
                    unknownKeys?.Add(childPath);
            }
        }

        private static JsonObject Group(JsonObject parameters, string group)
        {
            if (group.Length == 0)
                return parameters;

            if (parameters[group] is not JsonObject node)
                parameters[group] = node = new JsonObject();
            return node;
        }

        private static JsonArray Floats(float[] values)
        {
            return new JsonArray(values.Select(v => (JsonNode)v).ToArray());
        }

        private static JsonValueKind Kind(JsonNode? node)
        {
            return node?.GetValueKind() ?? JsonValueKind.Null;
        }

        private static JsonObject Object(JsonNode? node, string path)
        {
            return node as JsonObject ?? throw new FormatException($"{path} must be an object.");
        }

        private static bool Bool(JsonNode? node, string path)
        {
            return Kind(node) switch
            {
                JsonValueKind.True => true,
                JsonValueKind.False => false,
                _ => throw new FormatException($"{path} must be true or false."),
            };
        }

        private static string String(JsonNode? node, string path)
        {
            return Kind(node) == JsonValueKind.String ? node!.GetValue<string>() : throw new FormatException($"{path} must be a string.");
        }

        // Values beyond float range become infinite, which validation rejects.
        private static float Number(JsonNode? node, string path)
        {
            return Kind(node) == JsonValueKind.Number ? (float)node!.GetValue<double>() : throw new FormatException($"{path} must be a number.");
        }

        private static float[] Floats(JsonNode? node, int count, string path)
        {
            if (node is not JsonArray array || array.Count != count || array.Any(v => Kind(v) != JsonValueKind.Number))
                throw new FormatException($"{path} must be an array of {count} numbers.");
            return array.Select(v => (float)v!.GetValue<double>()).ToArray();
        }

        private static ulong Integer(JsonNode? node, ulong max, string path)
        {
            var value = Kind(node) == JsonValueKind.Number ? node!.GetValue<double>() : -1;
            if (value < 0 || value > max || value != Math.Floor(value))
                throw new FormatException($"{path} must be an integer from 0 to {max}.");
            return (ulong)value;
        }

        private static BaseMaterialFile.AlphaBlendModeType BlendMode(JsonNode? node, string path)
        {
            var name = Kind(node) == JsonValueKind.String ? node!.GetValue<string>() : "";
            foreach (var mode in BlendModes)
            {
                if (string.Equals(name, mode.ToString(), StringComparison.OrdinalIgnoreCase))
                    return mode;
            }

            throw new FormatException($"{path} must be None, Standard, Additive or Multiplicative.");
        }
    }
}
