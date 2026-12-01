using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace InsightCore.Transversal.Common.Localization
{
    /// <summary>
    /// Traducciones de respaldo para catálogos de sistema (Grupos Musculares y Países)
    /// cuando la base de datos aún no tiene poblado el campo NameEn.
    /// Si NameEn existe en la entidad, siempre tiene prioridad sobre este diccionario.
    /// </summary>
    public static class CatalogTranslations
    {
        private static readonly Dictionary<string, string> MuscleGroupsEsToEn = new(StringComparer.OrdinalIgnoreCase)
        {
            ["pecho"] = "Chest",
            ["pectorales"] = "Chest",
            ["espalda"] = "Back",
            ["dorsal"] = "Back",
            ["dorsales"] = "Back",
            ["pierna"] = "Legs",
            ["piernas"] = "Legs",
            ["cuadriceps"] = "Quadriceps",
            ["isquiotibiales"] = "Hamstrings",
            ["femorales"] = "Hamstrings",
            ["gluteo"] = "Glutes",
            ["gluteos"] = "Glutes",
            ["gemelos"] = "Calves",
            ["pantorrillas"] = "Calves",
            ["hombro"] = "Shoulders",
            ["hombros"] = "Shoulders",
            ["deltoides"] = "Shoulders",
            ["brazo"] = "Arms",
            ["brazos"] = "Arms",
            ["biceps"] = "Biceps",
            ["triceps"] = "Triceps",
            ["antebrazo"] = "Forearms",
            ["antebrazos"] = "Forearms",
            ["abdomen"] = "Abs",
            ["abdominales"] = "Abs",
            ["core"] = "Core",
            ["trapecio"] = "Traps",
            ["trapecios"] = "Traps",
            ["lumbar"] = "Lower Back",
            ["lumbares"] = "Lower Back",
            ["cardio"] = "Cardio",
            ["cardiovascular"] = "Cardio",
            ["cuerpo completo"] = "Full Body",
            ["full body"] = "Full Body",
            ["movilidad"] = "Mobility",
            ["estiramiento"] = "Stretching",
            ["estiramientos"] = "Stretching",
            ["funcional"] = "Functional",
            ["aductores"] = "Adductors",
            ["abductores"] = "Abductors"
        };

        private static readonly Dictionary<string, string> CountriesEsToEn = new(StringComparer.OrdinalIgnoreCase)
        {
            ["estados unidos"] = "United States",
            ["espana"] = "Spain",
            ["mexico"] = "Mexico",
            ["brasil"] = "Brazil",
            ["alemania"] = "Germany",
            ["francia"] = "France",
            ["italia"] = "Italy",
            ["reino unido"] = "United Kingdom",
            ["canada"] = "Canada",
            ["republica dominicana"] = "Dominican Republic",
            ["panama"] = "Panama",
            ["peru"] = "Peru",
            ["paises bajos"] = "Netherlands",
            ["suiza"] = "Switzerland",
            ["suecia"] = "Sweden",
            ["noruega"] = "Norway",
            ["belgica"] = "Belgium",
            ["polonia"] = "Poland",
            ["grecia"] = "Greece",
            ["japon"] = "Japan",
            ["corea del sur"] = "South Korea",
            ["rusia"] = "Russia",
            ["sudafrica"] = "South Africa",
            ["nueva zelanda"] = "New Zealand",
            ["irlanda"] = "Ireland",
            ["dinamarca"] = "Denmark",
            ["finlandia"] = "Finland",
            ["turquia"] = "Turkey",
            ["egipto"] = "Egypt",
            ["marruecos"] = "Morocco",
            ["filipinas"] = "Philippines"
        };

        public static string TranslateMuscleGroupName(string name, string? nameEn = null, string? language = null)
        {
            if (string.IsNullOrWhiteSpace(name) || !LanguageHelper.IsEnglish(language))
                return name;

            if (!string.IsNullOrWhiteSpace(nameEn))
                return nameEn;

            var normalizedKey = RemoveDiacritics(name.Trim());
            return MuscleGroupsEsToEn.TryGetValue(normalizedKey, out var translated)
                ? translated
                : name;
        }

        public static string? TranslateOptionalText(string? valueEs, string? valueEn, string? language = null)
        {
            if (!LanguageHelper.IsEnglish(language))
                return valueEs;

            return !string.IsNullOrWhiteSpace(valueEn) ? valueEn : valueEs;
        }

        public static string TranslateCountryName(string name, string? nameEn = null, string? language = null)
        {
            if (string.IsNullOrWhiteSpace(name) || !LanguageHelper.IsEnglish(language))
                return name;

            if (!string.IsNullOrWhiteSpace(nameEn))
                return nameEn;

            var normalizedKey = RemoveDiacritics(name.Trim());
            return CountriesEsToEn.TryGetValue(normalizedKey, out var translated)
                ? translated
                : name;
        }

        private static string RemoveDiacritics(string text)
        {
            var normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder(normalized.Length);
            foreach (var c in normalized)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                    sb.Append(c);
            }
            return sb.ToString().Normalize(NormalizationForm.FormC);
        }
    }
}

