namespace MaterialLib
{
    public sealed record TruePbrValidationResult(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings);

    public static class TruePbrValidator
    {
        public static TruePbrValidationResult Validate(TruePbrSection section)
        {
            var errors = new List<string>();
            var warnings = new List<string>();

            if (section.Version != TruePbrSchema.Version)
                errors.Add($"Version must be {TruePbrSchema.Version} (is {section.Version}).");

            ValidateFeatures(section, errors);
            ValidateParameters(section, errors);
            ValidateTextures(section, errors, warnings);

            var emissiveScale = section.Common.EmissiveScale;
            if (!float.IsFinite(emissiveScale) || emissiveScale < 0)
                errors.Add("Emissive Scale must be finite and at least 0.");

            return new TruePbrValidationResult(errors, warnings);
        }

        private static void ValidateFeatures(TruePbrSection section, List<string> errors)
        {
            var features = TruePbrSchema.Features.ToDictionary(f => f.Name);
            foreach (var feature in TruePbrSchema.Features.Where(section.HasFeature))
            {
                foreach (var name in feature.Requires ?? [])
                {
                    if (!section.HasFeature(features[name]))
                        errors.Add($"{feature.Label} needs {features[name].Label}.");
                }

                foreach (var name in feature.Excludes ?? [])
                {
                    if (section.HasFeature(features[name]))
                        errors.Add($"{feature.Label} cannot be combined with {features[name].Label}.");
                }
            }
        }

        private static void ValidateParameters(TruePbrSection section, List<string> errors)
        {
            foreach (var parameter in TruePbrSchema.Parameters)
            {
                for (int i = 0; i < parameter.Count; i++)
                {
                    var value = section.Parameters[parameter.Index + i];
                    if (!float.IsFinite(value) || value < parameter.Min || value > parameter.Max)
                    {
                        var lower = float.IsInfinity(parameter.Min) ? "" : $", at least {parameter.Min}";
                        var upper = float.IsInfinity(parameter.Max) ? "" : $"{(lower.Length == 0 ? "," : " and")} at most {parameter.Max}";
                        errors.Add($"{parameter.ComponentLabel(i)} must be finite{lower}{upper} (is {value}).");
                    }
                }
            }
        }

        private static void ValidateTextures(TruePbrSection section, List<string> errors, List<string> warnings)
        {
            foreach (var slot in TruePbrSchema.Textures)
            {
                var path = section.Textures[slot.Index];
                if (string.IsNullOrEmpty(path))
                {
                    var feature = slot.RequiredByFeature == null ? null : TruePbrSchema.Features.First(f => f.Name == slot.RequiredByFeature);
                    if (slot.Required)
                        errors.Add($"{slot.Label} texture is required.");
                    else if (feature != null && section.HasFeature(feature))
                        errors.Add($"{slot.Label} texture is required by {feature.Label}.");
                }
                else if (slot.PbrOnly && !path.StartsWith(@"pbr\", StringComparison.OrdinalIgnoreCase) && !path.StartsWith("pbr/", StringComparison.OrdinalIgnoreCase))
                {
                    warnings.Add($"{slot.Label} texture is not under pbr\\; vanilla has no such map.");
                }
            }
        }
    }
}
