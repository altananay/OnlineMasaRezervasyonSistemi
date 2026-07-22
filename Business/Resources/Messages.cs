using System.Globalization;
using System.Resources;

namespace Business.Resources
{
    /// <summary>
    /// Culture-aware lookup for validation and business-rule messages.
    /// Resolution follows <see cref="CultureInfo.CurrentUICulture"/>, which ASP.NET Core's
    /// request localization middleware sets per request — so no localizer needs to be
    /// injected into the Business layer and no extra package is required.
    /// </summary>
    public static class Messages
    {
        private static readonly ResourceManager Manager =
            new("Business.Resources.Messages", typeof(Messages).Assembly);

        /// <summary>Returns the localized text, or the key itself when no resource exists.</summary>
        public static string Get(string key)
        {
            return Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        }

        public static string Format(string key, params object[] arguments)
        {
            string template = Get(key);

            return arguments.Length == 0
                ? template
                : string.Format(CultureInfo.CurrentUICulture, template, arguments);
        }
    }
}
