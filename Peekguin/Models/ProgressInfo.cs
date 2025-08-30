namespace Peekguin.Models
{
    // NOTE (ID): Fase progres untuk komunikasi Service -> UI
    public enum ProgressPhase
    {
        Progress, // update persentase berbasis tick
        Copying,  // sedang menyalin 1 file
        Done      // selesai seluruh proses
    }

    // NOTE (ID): Payload progres
    public sealed class ProgressInfo
    {
        public ProgressPhase Phase { get; set; }
        public string Message { get; set; }           // teks status
        public string CurrentSource { get; set; }     // nama file sumber (jika ada)
        public string CurrentDest { get; set; }       // nama file tujuan (jika ada)
        public int Processed { get; set; }            // jumlah file berhasil disalin

        // --- Progress berbasis detik ---
        public int CurrentTick { get; set; }          // detik ke-n yang sudah diproses
        public int TotalTicks { get; set; }           // total detik dalam rentang
    }
}
