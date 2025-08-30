namespace Peekguin.Models
{
    // NOTE (ID): Snapshot status konektivitas & credential
    public sealed class ClientStatus
    {
        public string Key { get; set; }
        public string Name { get; set; }
        public string Ip { get; set; }
        public string Folder { get; set; }
        public bool PingOk { get; set; }
        public bool ShareOk { get; set; }
        public bool CredentialInstalled { get; set; }
        public string Message { get; set; } // detail
    }
}