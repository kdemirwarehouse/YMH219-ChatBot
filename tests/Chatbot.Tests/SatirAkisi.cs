using System.Text;

namespace Chatbot.Tests;

/// <summary>
/// Ollama'nın akış cevabını taklit eder: her satır ayrı bir parçadır ve parçalar arasında
/// isteğe bağlı bekleme olur. Satırlar bitince akış kapanır (ya da hata fırlatır).
/// </summary>
internal sealed class SatirAkisi : Stream
{
    private readonly Queue<byte[]> parcalar;
    private readonly TimeSpan bekleme;
    private readonly Exception? sonundaHata;
    private byte[] mevcut = [];
    private int konum;

    public SatirAkisi(IEnumerable<string> satirlar, TimeSpan? bekleme = null, Exception? sonundaHata = null)
    {
        parcalar = new Queue<byte[]>(satirlar.Select(s => Encoding.UTF8.GetBytes(s + "\n")));
        this.bekleme = bekleme ?? TimeSpan.Zero;
        this.sonundaHata = sonundaHata;
    }

    public override async ValueTask<int> ReadAsync(Memory<byte> hedef, CancellationToken ct = default)
    {
        if (konum >= mevcut.Length)
        {
            if (parcalar.Count == 0)
                return sonundaHata is null ? 0 : throw sonundaHata;

            if (bekleme > TimeSpan.Zero)
                await Task.Delay(bekleme, ct);
            ct.ThrowIfCancellationRequested();
            mevcut = parcalar.Dequeue();
            konum = 0;
        }

        var n = Math.Min(hedef.Length, mevcut.Length - konum);
        mevcut.AsMemory(konum, n).CopyTo(hedef);
        konum += n;
        return n;
    }

    public override int Read(byte[] buffer, int offset, int count) =>
        ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();

    public override bool CanRead => true;
    public override bool CanSeek => false;
    public override bool CanWrite => false;
    public override long Length => throw new NotSupportedException();
    public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
    public override void Flush() { }
    public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
    public override void SetLength(long value) => throw new NotSupportedException();
    public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
}

/// <summary>Gelen parçaları sırayla bir listeye yazan basit IProgress (testte iş parçacığı karışmasın diye).</summary>
internal sealed class ListeIlerleme : IProgress<string>
{
    public List<string> Parcalar { get; } = new();

    public void Report(string value) => Parcalar.Add(value);
}
