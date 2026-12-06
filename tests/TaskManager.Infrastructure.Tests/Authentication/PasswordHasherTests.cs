using TaskManager.Infrastructure.Authentication;

namespace TaskManager.Infrastructure.Tests.Authentication;

public class PasswordHasherTests
{
    private readonly PasswordHasher _hasher = new();

    [Fact]
    public void Hash_DoesNotContainThePlainPassword()
    {
        var hash = _hasher.Hash("correct-horse");

        Assert.DoesNotContain("correct-horse", hash);
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        Assert.NotEqual(_hasher.Hash("correct-horse"), _hasher.Hash("correct-horse"));
    }

    [Fact]
    public void Verify_WithTheRightPassword_ReturnsTrue()
    {
        var hash = _hasher.Hash("correct-horse");

        Assert.True(_hasher.Verify(hash, "correct-horse"));
    }

    [Fact]
    public void Verify_WithTheWrongPassword_ReturnsFalse()
    {
        var hash = _hasher.Hash("correct-horse");

        Assert.False(_hasher.Verify(hash, "Correct-horse"));
    }
}
