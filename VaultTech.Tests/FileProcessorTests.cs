using System.Security.Cryptography;
using System.Text;
using VaultTech.Business.Processing;
using VaultTech.Business.Security;

namespace VaultTech.Tests;

public class FileProcessorTests
{
    private readonly FileProcessorFactory _factory = new(new AesEncryptionStrategy());
    private readonly FileProcessingContext _context = new()
    {
        Key = RandomNumberGenerator.GetBytes(32),
        Iv = RandomNumberGenerator.GetBytes(12),
        ContentType = "application/pdf"
    };

    private static byte[] Repetitive() => Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("VaultTech ", 2000)));

    [Fact]
    public void Sikistirma_AcincaAyniVeriyiVerir()
    {
        var processor = _factory.Create(ProcessingSteps.Compression);
        var data = Repetitive();

        var packed = processor.ProcessUpload(data, _context);

        Assert.True(packed.Length < data.Length);
        Assert.Equal(data, processor.ProcessDownload(packed, _context));
    }

    [Fact]
    public void StandartHat_YukleIndir_AyniVeriyiVerir()
    {
        var processor = _factory.Create();
        var data = Repetitive();

        var stored = processor.ProcessUpload(data, _context);

        Assert.Equal(data, processor.ProcessDownload(stored, _context));
    }

    [Fact]
    public void StandartHat_OnceSikistirirSonraSifreler()
    {
        var data = Repetitive();
        var stored = _factory.Create().ProcessUpload(data, _context);

        // Şifre çözülünce geriye sıkıştırılmış veri kalmalı: GZip başlığı 1F 8B ile başlar.
        var decrypted = new AesEncryptionStrategy().Decrypt(stored, _context.Key!, _context.Iv!);
        Assert.Equal(0x1F, decrypted[0]);
        Assert.Equal(0x8B, decrypted[1]);
        Assert.True(stored.Length < data.Length);
    }

    [Fact]
    public void Filigran_MetinDosyasinaIndireniEkler()
    {
        var processor = _factory.Create(ProcessingSteps.Watermark);
        var context = new FileProcessingContext { ContentType = "text/plain", DownloadedBy = "meral" };

        var text = Encoding.UTF8.GetString(processor.ProcessDownload(Encoding.UTF8.GetBytes("merhaba"), context));

        Assert.StartsWith("merhaba", text);
        Assert.Contains("Bu dosyayı meral", text);
    }

    [Fact]
    public void Filigran_IkiliDosyayaDokunmaz()
    {
        var processor = _factory.Create(ProcessingSteps.Watermark);
        var context = new FileProcessingContext { ContentType = "image/png", DownloadedBy = "meral" };
        var data = new byte[] { 1, 2, 3 };

        Assert.Equal(data, processor.ProcessDownload(data, context));
    }
}
