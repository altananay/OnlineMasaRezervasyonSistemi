using Core.Security.Hashing;
using Shouldly;
using Xunit;

namespace Business.Tests.Security
{
    public class Pbkdf2PasswordHasherTests
    {
        private readonly Pbkdf2PasswordHasher _hasher = new();

        [Fact]
        public void Verify_ReturnsTrue_ForTheOriginalPassword()
        {
            PasswordHashResult result = _hasher.Hash("Correct-Horse-1");

            _hasher.Verify("Correct-Horse-1", result.Hash, result.Salt).ShouldBeTrue();
        }

        [Fact]
        public void Verify_ReturnsFalse_ForAWrongPassword()
        {
            PasswordHashResult result = _hasher.Hash("Correct-Horse-1");

            _hasher.Verify("correct-horse-1", result.Hash, result.Salt).ShouldBeFalse();
        }

        [Fact]
        public void Hash_UsesAFreshSaltEachTime_SoIdenticalPasswordsDifferOnDisk()
        {
            PasswordHashResult first = _hasher.Hash("same-password");
            PasswordHashResult second = _hasher.Hash("same-password");

            first.Salt.ShouldNotBe(second.Salt);
            first.Hash.ShouldNotBe(second.Hash);
        }

        [Fact]
        public void Hash_ProducesSizesThatFitTheColumnLimits()
        {
            PasswordHashResult result = _hasher.Hash("whatever");

            result.Hash.Length.ShouldBe(32);
            result.Salt.Length.ShouldBe(16);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void Hash_Rejects_BlankPasswords(string password)
        {
            Should.Throw<ArgumentException>(() => _hasher.Hash(password));
        }

        [Fact]
        public void Verify_ReturnsFalse_WhenStoredMaterialIsMalformed()
        {
            _hasher.Verify("password", hash: [], salt: []).ShouldBeFalse();
        }
    }
}
