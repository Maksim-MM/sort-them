using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;

namespace SortThem.Web
{
    public static class WebLocales
    {
        static readonly HashSet<string> Codes = new HashSet<string> { "en", "ru", "es", "de", "fr", "it", "pt-BR", "tr", "pl" };

        class PlatformSelector : IStartupLocaleSelector
        {
            public Locale GetStartupLocale(ILocalesProvider availableLocales)
            {
                var lang = Application.systemLanguage;
                if (IsCrazyGames())
                {
                    Locale system = availableLocales.GetLocale(SystemCode(lang));
                    if (system != null) return system;
                }
                string code = PlatformCode();
                Locale locale = code != null ? availableLocales.GetLocale(code) : null;
                if (locale != null) return locale;
                bool ru = lang == SystemLanguage.Russian || lang == SystemLanguage.Ukrainian || lang == SystemLanguage.Belarusian;
                return availableLocales.GetLocale(ru ? "ru" : "en");
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Init()
        {
            if (!LocalizationSettings.HasSettings) return;
            LocalizationSettings.StartupLocaleSelectors.Insert(0, new PlatformSelector());
            LocalizationSettings.InitializationOperation.Completed += _ => Filter();
        }

        static void Filter()
        {
            var available = LocalizationSettings.AvailableLocales;
            if (available == null) return;
            available.Locales.RemoveAll(l => l == null || !Codes.Contains(l.Identifier.Code));
        }

        static bool IsCrazyGames()
        {
            try { return Playgama.Bridge.platform.id == "crazy_games"; }
            catch { return false; }
        }

        static string SystemCode(SystemLanguage lang)
        {
            switch (lang)
            {
                case SystemLanguage.Russian:
                case SystemLanguage.Ukrainian:
                case SystemLanguage.Belarusian: return "ru";
                case SystemLanguage.Spanish: return "es";
                case SystemLanguage.German: return "de";
                case SystemLanguage.French: return "fr";
                case SystemLanguage.Italian: return "it";
                case SystemLanguage.Portuguese: return "pt-BR";
                case SystemLanguage.Turkish: return "tr";
                case SystemLanguage.Polish: return "pl";
                default: return "en";
            }
        }

        static string PlatformCode()
        {
            string lang;
            try { lang = Playgama.Bridge.platform.language; }
            catch { return null; }
            if (string.IsNullOrEmpty(lang)) return null;
            int cut = lang.IndexOfAny(new[] { '-', '_' });
            string code = (cut > 0 ? lang.Substring(0, cut) : lang).Trim().ToLowerInvariant();
            if (code == "pt") return "pt-BR";
            if (code == "uk" || code == "be") return "ru";
            return Codes.Contains(code) ? code : null;
        }
    }
}
