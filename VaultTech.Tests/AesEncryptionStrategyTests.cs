using System.Security.Cryptography;
using System.Text;
using VaultTech.Business.Security;

namespace VaultTech.Tests;

public class AesEncryptionStrategyTests
{
    private readonly IEncryptionStrategy _strategy = new AesEncryptionStrategy();
    private readonly byte[] _data = Encoding.UTF8.GetBytes("Çok gizli dosya içeriği");
    private readonly byte[] _key;
    private readonly byte[] _iv;

    public AesEncryptionStrategyTests()
    {
        _key = RandomNumberGenerator.GetBytes(_strategy.KeySizeBytes);
        _iv = RandomNumberGenerator.GetBytes(_strategy.IvSizeBytes);
    }

    [Fact]
    public void SifreleCoz_AyniVeriyiVerir()
    {
        var encrypted = _strategy.Encrypt(_data, _key, _iv);

        Assert.Equal(_data, _strategy.Decrypt(encrypted, _key, _iv));
    }

    [Fact]
    public void SifreleCoz_BosDosyadaCalisir()
    {
        var encrypted = _strategy.Encrypt([], _key, _iv);

        Assert.Empty(_strategy.Decrypt(encrypted, _key, _iv));
    }

    [Fact]
    public void Encrypt_VeriyiOkunmazYapar()
    {
        var encrypted = _strategy.Encrypt(_data, _key, _iv);

        Assert.NotEqual(_data, encrypted[.._data.Length]);
    }

    [Fact]
    public void Decrypt_YanlisAnahtar_HataVerir()
    {
        var encrypted = _strategy.Encrypt(_data, _key, _iv);
        var wrongKey = RandomNumberGenerator.GetBytes(_strategy.KeySizeBytes);

        Assert.ThrowsAny<CryptographicException>(() => _strategy.Decrypt(encrypted, wrongKey, _iv));
    }

    [Fact]
    public void Decrypt_DegistirilmisVeri_HataVerir()
    {
        var encrypted = _strategy.Encrypt(_data, _key, _iv);
        encrypted[0] ^= 1;

        Assert.ThrowsAny<CryptographicException>(() => _strategy.Decrypt(encrypted, _key, _iv));
    }

    [Fact]
    public void Encrypt_YanlisAnahtarBoyu_HataVerir()
    {
        Assert.Throws<ArgumentException>(() => _strategy.Encrypt(_data, new byte[10], _iv));
    }
}
