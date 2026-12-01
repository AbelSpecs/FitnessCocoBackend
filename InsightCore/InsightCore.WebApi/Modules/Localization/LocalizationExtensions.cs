using InsightCore.Transversal.Common.Localization;
using Microsoft.AspNetCore.Builder;
using System.Globalization;

namespace InsightCore.WebApi.Modules.Localization
{
    public static class LocalizationExtensions
    {
        /// <summary>
        /// Middleware ligero de localización por petición HTTP.
        /// Prioridad: query param ?lang= -> cabecera Accept-Language -> fallback "es" (clientes legacy).
        /// Regla: cualquier variante de español (es, es-VE, es-MX, es-ES...) -> "es"; cualquier otro idioma explícito -> "en".
        /// </summary>
        public static IApplicationBuilder UsePyrosLocalization(this IApplicationBuilder app)
        {
            return app.Use(async (context, next) =>
            {
                var queryLang = context.Request.Query["lang"].ToString();
                var headerLang = context.Request.Headers.AcceptLanguage.ToString();

                var raw = !string.IsNullOrWhiteSpace(queryLang) ? queryLang : headerLang;
                var explicitLang = LanguageHelper.NormalizeOrNull(raw);
                var effectiveLang = explicitLang ?? LanguageHelper.DefaultLanguage;

                var prevCulture = CultureInfo.CurrentCulture;
                var prevUICulture = CultureInfo.CurrentUICulture;

                var targetCulture = CultureInfo.GetCultureInfo(effectiveLang);
                CultureInfo.CurrentCulture = targetCulture;
                CultureInfo.CurrentUICulture = targetCulture;

                using (LanguageHelper.BeginRequestScope(effectiveLang, explicitLang is not null))
                {
                    try
                    {
                        await next();
                    }
                    finally
                    {
                        CultureInfo.CurrentCulture = prevCulture;
                        CultureInfo.CurrentUICulture = prevUICulture;
                    }
                }
            });
        }
    }
}

