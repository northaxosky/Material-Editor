namespace MaterialLib
{
    // Fields the PBR material keeps apart from the vanilla one.
    public sealed class TruePbrCommon
    {
        public bool TileU { get; set; } = true;
        public bool TileV { get; set; } = true;
        public float[] UvOffset { get; set; } = [0, 0];
        public float[] UvScale { get; set; } = [1, 1];
        public float Alpha { get; set; } = 1.0f;
        public BaseMaterialFile.AlphaBlendModeType AlphaBlendMode { get; set; } = BaseMaterialFile.AlphaBlendModeType.None;
        public bool AlphaTest { get; set; }
        public byte AlphaTestRef { get; set; } = 128;
        public bool Refraction { get; set; }
        public bool RefractionFalloff { get; set; }
        public float RefractionPower { get; set; }
        public bool ModelSpaceNormals { get; set; }
        public bool Emissive { get; set; }

        // Linear floats; may exceed 1.
        public float[] EmissiveColor { get; set; } = [1, 1, 1];
        public float EmissiveScale { get; set; } = 1.0f;
        public bool ExternalEmittance { get; set; }
    }
}
