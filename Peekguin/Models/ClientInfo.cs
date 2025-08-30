namespace Peekguin.Models
{
    // NOTE (ID): Model data client
    public sealed class ClientInfo
    {
        public string Key { get; set; }      // ID internal (Client1, Client2, ...)
        public string Name { get; set; }     // Nama yang tampil di UI
        public string Ip { get; set; }       // IP/host
        public string Folder { get; set; }   // UNC final
        public string TemplateOverride { get; set; }
        public override string ToString() => Name;
    }
}