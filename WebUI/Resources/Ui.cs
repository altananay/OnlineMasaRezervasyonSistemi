using System.Globalization;
using System.Resources;

namespace WebUI.Resources
{
    /// <summary>
    /// Culture-aware lookup for interface text. Views pull it in through
    /// <c>@using static WebUI.Resources.Ui</c> and call <c>@T("Nav_Calendar")</c>.
    /// Resolution follows CurrentUICulture, which the request localization middleware
    /// sets from the language cookie.
    /// </summary>
    public static class Ui
    {
        private static readonly ResourceManager Manager =
            new("WebUI.Resources.UiText", typeof(Ui).Assembly);

        public static string T(string key)
        {
            return Manager.GetString(key, CultureInfo.CurrentUICulture) ?? key;
        }

        public static string T(string key, params object[] arguments)
        {
            return string.Format(CultureInfo.CurrentUICulture, T(key), arguments);
        }

        /// <summary>
        /// Localized label for a seeded status. Status rows store a culture-neutral
        /// name, and the display text lives with the other business messages.
        /// </summary>
        public static string StatusName(string storedName)
        {
            return Business.Resources.Messages.Get($"Status_{storedName}");
        }

        /// <summary>Bootstrap contextual colour for a status id.</summary>
        public static string StatusColor(int statusId) => statusId switch
        {
            Entity.Concrete.Status.Approved => "success",
            Entity.Concrete.Status.Cancelled => "danger",
            Entity.Concrete.Status.Completed => "secondary",
            _ => "warning"
        };
    }
}
