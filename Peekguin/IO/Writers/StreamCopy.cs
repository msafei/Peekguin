using System.IO;

namespace Peekguin.IO.Writers
{
    // NOTE (ID): Penyalinan file berbasis stream (hemat memori)
    public static class StreamCopy
    {
        public static void CopyStreamed(string src, string dst)
        {
            const int BUFFER = 1 << 16; // 64KB
            using (var input = new FileStream(src, FileMode.Open, FileAccess.Read, FileShare.Read, BUFFER, FileOptions.SequentialScan))
            using (var output = new FileStream(dst, FileMode.Create, FileAccess.Write, FileShare.None, BUFFER, FileOptions.SequentialScan))
            {
                input.CopyTo(output, BUFFER);
            }
        }
    }
}
