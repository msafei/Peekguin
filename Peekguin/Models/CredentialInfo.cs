namespace Peekguin.Models
{
    // NOTE (ID): Info credential dari App.config
    public sealed class CredentialInfo
    {
        public string ClientKey { get; set; }
        public string Username { get; set; } // boleh 'user' / 'host\user' / 'domain\user'
        public string Password { get; set; }
    }
}