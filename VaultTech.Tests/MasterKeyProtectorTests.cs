using System.Security.Cryptography;
using VaultTech.Business.Security;

namespace VaultTech.Tests;

public class MasterKeyProtectorTests
{
    private readonly IKeyProtector _protector = new MasterKeyProtector(NewMasterKey());
    private readonly byte[] _fileKey = RandomNumberGenerator.GetBytes(32);

    private static string NewMasterKey() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    [Fact]
    public void KoruAc_AyniAnahtariVerir()
    {
        var protectedKey = _protector.Protect(_fileKey);

        Assert.Equal(_fileKey, _protector.Unprotect(protectedKey));
    }

    [Fact]
    public void Protect_AyniAnahtar_FarkliSonucUretir()
    {
        Assert.NotEqual(_protector.Protect(_fileKey), _protector.Protect(_fileKey));
    }

    [Fact]
    public void Unprotect_BaskaAnaAnahtar_HataVerir()
    {
        var protectedKey = _protector.Protect(_fileKey);
        var other = new MasterKeyProtector(NewMasterKey());

        Assert.ThrowsAny<CryptographicException>(() => other.Unprotect(protectedKey));
    }

    [Fact]
    public void Unprotect_BozukKayit_HataVerir()
    {
        Assert.ThrowsAny<CryptographicException>(() => _protector.Unprotect("bozuk kayıt!"));
        Assert.ThrowsAny<CryptographicException>(() => _protector.Unprotect("AAAA"));
    }

    [Fact]
    public void AnaAnahtarYoksa_AcikHataVerir()
    {
        Assert.Throws<InvalidOperationException>(() => new MasterKeyProtector(null));
        Assert.Throws<InvalidOperationException>(() => new MasterKeyProtector(" "));
    }

    [Fact]
    public void AnaAnahtarGecersizse_HataVerir()
    {
        Assert.Throws<InvalidOperationException>(() => new MasterKeyProtector("base64 değil!"));
        Assert.Throws<InvalidOperationException>(() => new MasterKeyProtector(Convert.ToBase64String(new byte[16])));
    }
}
