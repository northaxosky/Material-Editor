namespace MaterialLib
{
    public sealed class TruePbrSection
    {
        public TruePbrSection()
        {
            Array.Fill(Textures, "");
            foreach (var parameter in TruePbrSchema.Parameters)
                Array.Fill(Parameters, parameter.Default, parameter.Index, parameter.Count);
        }

        public uint Version { get; set; } = TruePbrSchema.Version;

        public TruePbrCommon Common { get; set; } = new();

        public string[] Textures { get; } = new string[TruePbrSchema.Textures.Count];

        public uint FeatureFlags { get; set; }

        public float[] Parameters { get; } = new float[TruePbrSchema.ParameterCount];

        public bool FuzzRoughnessTexture { get; set; }

        public bool HasFeature(TruePbrFeature feature)
        {
            return (FeatureFlags & feature.Mask) != 0;
        }

        public void SetFeature(TruePbrFeature feature, bool enabled)
        {
            FeatureFlags = enabled ? FeatureFlags | feature.Mask : FeatureFlags & ~feature.Mask;
        }

        // What the game reads for keys the TruePBR object leaves out.
        public static TruePbrSection FromMaterial(BGSM material)
        {
            var emittance = BaseMaterialFile.Color.FromUInt32(material.EmittanceColor);
            var section = new TruePbrSection();
            section.Common = new TruePbrCommon
            {
                TileU = material.TileU,
                TileV = material.TileV,
                UvOffset = [material.UOffset, material.VOffset],
                UvScale = [material.UScale, material.VScale],
                Alpha = material.Alpha,
                AlphaBlendMode = material.AlphaBlendMode,
                AlphaTest = material.AlphaTest,
                AlphaTestRef = material.AlphaTestRef,
                Refraction = material.Refraction,
                RefractionFalloff = material.RefractionFalloff,
                RefractionPower = material.RefractionPower,
                ModelSpaceNormals = material.ModelSpaceNormals,
                Emissive = material.EmitEnabled,
                EmissiveColor = [emittance.R, emittance.G, emittance.B],
                EmissiveScale = material.EmittanceMult,
                ExternalEmittance = material.ExternalEmittance,
            };
            section.Textures[0] = material.DiffuseTexture ?? "";
            section.Textures[1] = material.NormalTexture ?? "";
            // The game binds the glow texture only for glow-mapped materials.
            section.Textures[2] = material.Glowmap && !material.Hair ? material.GlowTexture ?? "" : "";
            section.Textures[7] = material.GrayscaleToPaletteColor ? material.GreyscaleTexture ?? "" : "";
            return section;
        }
    }
}
