using System;
using System.Globalization;
using System.Linq;
using System.Threading;

namespace InsightCore.Transversal.Common.Localization
{
    /// <summary>
    /// Utilidad centralizada de resolución y normalización de idioma para PyrosFit.
    /// Regla oficial:
    /// - Cualquier variante de español (es, es-ES, es-VE, es-MX, es-US, etc.) -> "es".
    /// - Cualquier otro idioma explícito (en, en-US, fr, pt, etc.) -> "en".
    /// - Si no se especifica idioma en la petición (clientes legacy), mantiene fallback a "es".
    /// </summary>
    public static class LanguageHelper
    {
        public const string Spanish = "es";
        public const string English = "en";
        public const string DefaultLanguage = Spanish;

        private static readonly AsyncLocal<RequestLanguageState?> CurrentState = new();

        private sealed record RequestLanguageState(string Language, bool IsExplicit);

        /// <summary>
        /// Normaliza un código de idioma o cabecera Accept-Language a "es" o "en".
        /// </summary>
        public static string Normalize(string? rawLanguage, string fallback = DefaultLanguage)
        {
            var normalized = NormalizeOrNull(rawLanguage);
            return normalized ?? fallback;
        }

        /// <summary>
        /// Normaliza un valor de idioma o cabecera Accept-Language a "es" o "en".
        /// Retorna null si la entrada está vacía.
        /// </summary>
        public static string? NormalizeOrNull(string? rawLanguage)
        {
            if (string.IsNullOrWhiteSpace(rawLanguage))
                return null;

            // Tomamos el primer idioma con mayor prioridad (respeta q-values si están presentes)
            var candidates = rawLanguage
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(entry =>
                {
                    var parts = entry.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                    var tag = parts[0].Trim();
                    double quality = 1.0;

                    for (int i = 1; i < parts.Length; i++)
                    {
                        if (parts[i].StartsWith("q=", StringComparison.OrdinalIgnoreCase) &&
                            double.TryParse(parts[i][2..], NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var parsedQ))
                        {
                            quality = parsedQ;
                        }
                    }

                    return (Tag: tag, Quality: quality);
                })
                .Where(x => !string.IsNullOrWhiteSpace(x.Tag) && x.Tag != "*" && x.Quality > 0)
                .OrderByDescending(x => x.Quality)
                .ToList();

            if (candidates.Count == 0)
                return null;

            var primary = candidates[0].Tag.ToLowerInvariant();
            if (primary == Spanish || primary.StartsWith("es-") || primary.StartsWith("es_"))
                return Spanish;

            return English;
        }

        /// <summary>
        /// Establece el idioma de la petición actual en el contexto asíncrono (AsyncLocal)
        /// y retorna un scope descartable que restaura el estado previo.
        /// </summary>
        public static IDisposable BeginRequestScope(string language, bool isExplicit)
        {
            var previous = CurrentState.Value;
            var normalized = Normalize(language);
            CurrentState.Value = new RequestLanguageState(normalized, isExplicit);
            return new ScopeRestore(previous);
        }

        /// <summary>
        /// Idioma efectivo de la petición actual ("es" o "en").
        /// Si no hay contexto HTTP activo, retorna DefaultLanguage ("es").
        /// </summary>
        public static string GetCurrentLanguage()
        {
            return CurrentState.Value?.Language ?? DefaultLanguage;
        }

        /// <summary>
        /// Retorna el idioma de la petición actual únicamente si el cliente envió
        /// explícitamente una cabecera Accept-Language o parámetro ?lang=.
        /// </summary>
        public static string? GetExplicitRequestLanguage()
        {
            var state = CurrentState.Value;
            return state is { IsExplicit: true } ? state.Language : null;
        }

        /// <summary>
        /// Resuelve el idioma para comunicaciones dirigidas a un usuario específico
        /// (correos en segundo plano, push notifications, etc.).
        /// Prioridad: idioma explícito > preferencia guardada del usuario > idioma de la petición > "es".
        /// </summary>
        public static string ResolveForRecipient(string? userPreferredLanguage, string? explicitLanguage = null)
        {
            return NormalizeOrNull(explicitLanguage)
                ?? NormalizeOrNull(userPreferredLanguage)
                ?? GetCurrentLanguage();
        }

        /// <summary>
        /// Resuelve el idioma para flujos iniciados por el propio usuario vía HTTP
        /// (registro, recuperación de contraseña, confirmación).
        /// Prioridad: idioma explícito en el request > preferencia guardada > "es".
        /// </summary>
        public static string ResolveForSelfAction(string? userPreferredLanguage, string? explicitLanguage = null)
        {
            return NormalizeOrNull(explicitLanguage)
                ?? GetExplicitRequestLanguage()
                ?? NormalizeOrNull(userPreferredLanguage)
                ?? DefaultLanguage;
        }

        public static bool IsEnglish(string? language = null)
        {
            var resolved = NormalizeOrNull(language) ?? GetCurrentLanguage();
            return string.Equals(resolved, English, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Selecciona entre la cadena en español o en inglés según el idioma activo o indicado.
        /// </summary>
        public static string Pick(string es, string en, string? language = null)
        {
            return IsEnglish(language) ? en : es;
        }

        private sealed class ScopeRestore : IDisposable
        {
            private readonly RequestLanguageState? _previous;
            private bool _disposed;

            public ScopeRestore(RequestLanguageState? previous)
            {
                _previous = previous;
            }

            public void Dispose()
            {
                if (_disposed) return;
                _disposed = true;
                CurrentState.Value = _previous;
            }
        }
    }
}

