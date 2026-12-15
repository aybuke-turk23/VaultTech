using VaultTech.Business.Security;

namespace VaultTech.Tests;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _hasher = new();

    [Fact]
    public void Verify_DogruParola_Gecer()
    {
        var hash = _hasher.Hash("Gizli-Parola1");

        Assert.True(_hasher.Verify("Gizli-Parola1", hash));
    }

    [Fact]
    public void Verify_YanlisParola_Gecmez()
    {
        var hash = _hasher.Hash("Gizli-Parola1");

        Assert.False(_hasher.Verify("gizli-parola1", hash));
    }

    [Fact]
    public void Hash_AyniParola_FarkliHashUretir()
    {
        var first = _hasher.Hash("Gizli-Parola1");
        var second = _hasher.Hash("Gizli-Parola1");

        Assert.NotEqual(first, second);
        Assert.True(_hasher.Verify("Gizli-Parola1", first));
        Assert.True(_hasher.Verify("Gizli-Parola1", second));
    }

    [Fact]
    public void Hash_TurSaltHashBiciminde()
    {
        var parts = _hasher.Hash("Gizli-Parola1").Split('.');

        Assert.Equal(3, parts.Length);
        Assert.Equal("100000", parts[0]);
        Assert.Equal(16, Convert.FromBase64String(parts[1]).Length);
        Assert.Equal(32, Convert.FromBase64String(parts[2]).Length);
    }
}
