using System.Text;

namespace MaterialLib.Tests
{
    public class TruePbrTests
    {
        private static string WriteJson(BaseMaterialFile material)
        {
            using var stream = new MemoryStream();
            MaterialJson.Write(stream, material);
            return Encoding.UTF8.GetString(stream.ToArray());
        }

        private static BGSM ReadJson(string json, ICollection<string>? unknownKeys = null)
        {
            return (BGSM)MaterialJson.Read(new MemoryStream(Encoding.UTF8.GetBytes(json)), typeof(BGSM), unknownKeys);
        }

        private static TruePbrSection NonDefaultSection()
        {
            var section = new TruePbrSection
            {
                Common = new TruePbrCommon
                {
                    TileU = false,
                    UvOffset = [0.25f, 0.5f],
                    UvScale = [2f, 3f],
                    Alpha = 0.75f,
                    AlphaBlendMode = BaseMaterialFile.AlphaBlendModeType.Additive,
                    AlphaTest = true,
                    AlphaTestRef = 90,
                    Refraction = true,
                    RefractionFalloff = true,
                    RefractionPower = 0.6f,
                    ModelSpaceNormals = true,
                    Emissive = true,
                    EmissiveColor = [4.5f, 0.25f, 2f],
                    EmissiveScale = 12f,
                    ExternalEmittance = true,
                },
                FuzzRoughnessTexture = true,
            };

            foreach (var slot in TruePbrSchema.Textures)
                section.Textures[slot.Index] = $"pbr\\test/{slot.Name}.dds";

            foreach (var name in new[] { "twoLayer", "coloredCoat", "interlayerParallax", "coatNormal" })
                section.SetFeature(TruePbrSchema.Features.First(f => f.Name == name), true);

            for (int i = 0; i < section.Parameters.Length; i++)
                section.Parameters[i] = 0.01f + i * 0.037f;

            return section;
        }

        private static string Describe(TruePbrSection section)
        {
            var c = section.Common;
            return string.Join("|", new object[]
            {
                section.Version, c.TileU, c.TileV, string.Join(",", c.UvOffset), string.Join(",", c.UvScale), c.Alpha, c.AlphaBlendMode,
                c.AlphaTest, c.AlphaTestRef, c.Refraction, c.RefractionFalloff, c.RefractionPower, c.ModelSpaceNormals, c.Emissive,
                string.Join(",", c.EmissiveColor), c.EmissiveScale, c.ExternalEmittance, string.Join(",", section.Textures),
                section.FeatureFlags, string.Join(",", section.Parameters), section.FuzzRoughnessTexture,
            });
        }

        [Fact]
        public void Json_RoundTripsSection()
        {
            var original = new BGSM { DiffuseTexture = "vanilla\\diffuse.dds", TruePBR = NonDefaultSection() };
            var json = WriteJson(original);

            Assert.Equal('{', json[0]);
            Assert.Contains("\"glintParameters\": {", json);
            Assert.Contains("\"pbr\\\\test/rmaos.dds\"", json);

            var unknown = new List<string>();
            var loaded = ReadJson(json, unknown);
            Assert.Empty(unknown);
            Assert.Equal("vanilla\\diffuse.dds", loaded.DiffuseTexture);
            Assert.Equal(Describe(original.TruePBR!), Describe(loaded.TruePBR!));
        }

        [Fact]
        public void Json_WritesBlendOffAsNone()
        {
            var json = WriteJson(new BGSM { TruePBR = new TruePbrSection() });

            Assert.Contains("\"eAlphaBlendMode\": \"None\"", json);
            Assert.DoesNotContain("\"Unknown\"", json);
        }

        [Fact]
        public void Json_OmitsSectionWhenAbsent()
        {
            Assert.DoesNotContain("TruePBR", WriteJson(new BGSM()));
        }

        [Fact]
        public void Json_AbsentKeysTakeTheVanillaValues()
        {
            var vanilla = WriteJson(new BGSM { DiffuseTexture = "a_d.dds", NormalTexture = "a_n.dds", GlowTexture = "a_g.dds", Glowmap = true, GreyscaleTexture = "a_grad.dds", GrayscaleToPaletteColor = true, UScale = 3f });
            var json = vanilla.TrimEnd().TrimEnd('}') + ", \"truepbr\": { \"textures\": { \"rmaos\": \"pbr\\\\a_rmaos.dds\" }, \"parameters\": { \"glintParameters\": { \"screenSpaceScale\": 2 } } } }";

            var section = ReadJson(json).TruePBR!;
            Assert.Equal(["a_d.dds", "a_n.dds", "a_g.dds", "", "pbr\\a_rmaos.dds", "", "", "a_grad.dds"], section.Textures);
            Assert.Equal([3f, 1f], section.Common.UvScale);
            Assert.Equal(2f, section.Parameters[TruePbrSchema.Parameters.First(p => p.Name == "screenSpaceScale").Index]);
        }

        public static TheoryData<string, string> MalformedSections => new()
        {
            { "\"common\": { \"alpha\": \"1\" }", "TruePBR.common.alpha must be a number." },
            { "\"parameters\": { \"coatColor\": [1, 1] }", "TruePBR.parameters.coatColor must be an array of 3 numbers." },
            { "\"features\": []", "TruePBR.features must be an object." },
        };

        [Theory]
        [MemberData(nameof(MalformedSections))]
        public void Json_MalformedSectionFailsToOpen(string body, string error)
        {
            var json = WriteJson(new BGSM()).TrimEnd().TrimEnd('}') + ", \"TruePBR\": { " + body + " } }";
            Assert.Equal(error, Assert.Throws<FormatException>(() => ReadJson(json)).Message);
        }

        [Fact]
        public void Json_SyntaxErrorNamesTheLine()
        {
            var error = Assert.Throws<FormatException>(() => ReadJson("{\n  \"bTileU\": true\n  \"bTileV\": true\n}"));
            Assert.StartsWith("JSON syntax error at line 3,", error.Message);
        }

        private static TruePbrSection ValidSection()
        {
            var section = new TruePbrSection();
            section.Textures[0] = "pbr\\a.dds";
            section.Textures[1] = "pbr/a_n.dds";
            section.Textures[4] = "PBR\\a_rmaos.dds";
            return section;
        }

        private static Action<TruePbrSection> Feature(string name)
        {
            return s => s.SetFeature(TruePbrSchema.Features.First(f => f.Name == name), true);
        }

        private static Action<TruePbrSection> Features(params string[] names)
        {
            return s => { foreach (var name in names) Feature(name)(s); };
        }

        private static Action<TruePbrSection> Parameter(string name, float value, int component = 0)
        {
            return s => s.Parameters[TruePbrSchema.Parameters.First(p => p.Name == name).Index + component] = value;
        }

        public static TheoryData<string, Action<TruePbrSection>, string> InvalidSections => new()
        {
            { "colored coat without two layer", Feature("coloredCoat"), "Colored Coat needs Two Layer" },
            { "two layer with subsurface", Features("twoLayer", "subsurface"), "Two Layer cannot be combined with Subsurface" },
            { "above maximum", Parameter("specularLevel", 1.5f), "Specular Level must be finite" },
            { "infinite fuzz roughness", Parameter("fuzzRoughness", float.PositiveInfinity), "Fuzz Roughness must be finite (is" },
            { "missing rmaos", s => s.Textures[4] = "", "RMAOS texture is required" },
            { "coat normal without features1", Features("twoLayer", "coatNormal"), "Features 1 texture is required" },
        };

        [Theory]
        [MemberData(nameof(InvalidSections))]
        public void Validate_RejectsInvalidSection(string _, Action<TruePbrSection> mutate, string expectedError)
        {
            var section = ValidSection();
            mutate(section);

            var result = TruePbrValidator.Validate(section);
            Assert.Contains(result.Errors, e => e.Contains(expectedError));
        }

        [Fact]
        public void Validate_AcceptsVanillaBaseAndNormal_AndWarnsPbrOnlyOutsidePbrFolder()
        {
            var section = ValidSection();
            section.Textures[0] = "shared\\vanilla_d.dds";
            section.Textures[1] = "shared\\vanilla_n.dds";
            var result = TruePbrValidator.Validate(section);
            Assert.Empty(result.Errors);
            Assert.Empty(result.Warnings);

            section.Textures[4] = "shared\\vanilla_s.dds";
            result = TruePbrValidator.Validate(section);
            Assert.Empty(result.Errors);
            Assert.Single(result.Warnings, w => w.Contains("RMAOS"));
        }
    }
}
