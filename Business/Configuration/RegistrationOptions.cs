namespace Business.Configuration
{
    public class RegistrationOptions
    {
        public const string SectionName = "Registration";

        /// <summary>
        /// Restricts self-registration to these e-mail domains (for example "fmc-ag.com").
        /// Empty means any domain is accepted. The pre-modernization code hardcoded a
        /// single company domain; it is configuration now so the app is not tied to it.
        /// </summary>
        public string[] AllowedEmailDomains { get; set; } = [];

        public int MinimumPasswordLength { get; set; } = 8;
    }
}
