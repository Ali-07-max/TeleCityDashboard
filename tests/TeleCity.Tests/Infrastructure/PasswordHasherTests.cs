using FluentAssertions;
using TeleCity.Infrastructure.Services;
using Xunit;

namespace TeleCity.Tests.Infrastructure;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ReturnsNonEmptyString()
    {
        var hash = PasswordHasher.Hash("MyPassword123");
        hash.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void Hash_ContainsSeparator()
    {
        var hash = PasswordHasher.Hash("test");
        hash.Should().Contain(":");
    }

    [Fact]
    public void Verify_CorrectPassword_ReturnsTrue()
    {
        var hash = PasswordHasher.Hash("CorrectPassword");
        PasswordHasher.Verify("CorrectPassword", hash).Should().BeTrue();
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var hash = PasswordHasher.Hash("CorrectPassword");
        PasswordHasher.Verify("WrongPassword", hash).Should().BeFalse();
    }

    [Fact]
    public void Verify_EmptyPassword_ReturnsFalse()
    {
        var hash = PasswordHasher.Hash("CorrectPassword");
        PasswordHasher.Verify("", hash).Should().BeFalse();
    }

    [Fact]
    public void TwoHashes_AreAlwaysDifferent_SaltRandomness()
    {
        var hash1 = PasswordHasher.Hash("SamePassword");
        var hash2 = PasswordHasher.Hash("SamePassword");
        hash1.Should().NotBe(hash2, "each hash uses a unique random salt");
    }

    [Fact]
    public void Verify_InvalidHashFormat_ReturnsFalse()
    {
        PasswordHasher.Verify("test", "not-a-valid-hash").Should().BeFalse();
    }
}
