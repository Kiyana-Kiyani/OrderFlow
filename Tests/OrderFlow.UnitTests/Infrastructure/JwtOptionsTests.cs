using FluentAssertions;
using OrderFlow.Infrastructure.Authentication;

namespace OrderFlow.UnitTests.Infrastructure
{
    public class JwtOptionsTests
    {
        private static JwtOptions Valid() => new()
        {
            Issuer = "OrderFlow",
            Audience = "OrderFlowClients",
            SecretKey = new string('k', JwtOptions.MinSecretKeyLength)
        };

        [Fact]
        public void Defaults_ShouldBeShortAccessToken_AndOneWeekRefreshToken()
        {
            var options = new JwtOptions();

            options.ExpirationMinutes.Should().Be(15);
            options.RefreshTokenExpirationDays.Should().Be(7);
        }

        [Fact]
        public void ValidOptions_ShouldHaveNoErrors()
        {
            Valid().GetErrors().Should().BeEmpty();
        }

        [Fact]
        public void ShortSecretKey_ShouldBeAnError()
        {
            var options = Valid();
            options.SecretKey = "too-short";

            options.GetErrors().Should().ContainSingle(e => e.Contains("SecretKey"));
        }

        [Fact]
        public void MissingIssuerAndAudience_ShouldBeErrors()
        {
            var options = Valid();
            options.Issuer = "";
            options.Audience = " ";

            options.GetErrors().Should().HaveCount(2);
        }

        [Fact]
        public void Validator_ShouldFail_WithTheExactProblem()
        {
            var options = Valid();
            options.SecretKey = "too-short";

            var result = new JwtOptionsValidator().Validate(null, options);

            result.Failed.Should().BeTrue();
            result.FailureMessage.Should().Contain("SecretKey must be at least 32 characters");
        }

        [Theory]
        [InlineData(0, 7)]
        [InlineData(1441, 7)]
        [InlineData(15, 0)]
        [InlineData(15, 91)]
        public void TokenLifetimesOutOfRange_ShouldBeAnError(int accessMinutes, int refreshDays)
        {
            var options = Valid();
            options.ExpirationMinutes = accessMinutes;
            options.RefreshTokenExpirationDays = refreshDays;

            options.GetErrors().Should().ContainSingle();
        }
    }
}
