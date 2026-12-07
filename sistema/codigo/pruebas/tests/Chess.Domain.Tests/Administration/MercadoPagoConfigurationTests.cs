using Chess.Domain.Administration;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Administration;

public sealed class MercadoPagoConfigurationTests
{
    [Fact]
    public void Leaves_the_singleton_identifier_unset_until_the_database_generates_it()
    {
        Assert.Equal(0, MercadoPagoConfiguration.Create().Id);
        Assert.Equal(0, SmtpConfiguration.Create().Id);
    }

    [Fact]
    public void Preserves_existing_protected_credentials_when_the_update_omits_them()
    {
        var actor = Guid.NewGuid();
        var configuration = MercadoPagoConfiguration.Create();
        configuration.Update(true, false, "https://chessai.local.test/", "protected-token", "protected-webhook", actor, DateTimeOffset.UtcNow);

        configuration.Update(true, true, "https://chessai.local.test", null, null, actor, DateTimeOffset.UtcNow.AddMinutes(1));

        Assert.Equal("protected-token", configuration.ProtectedAccessToken);
        Assert.Equal("protected-webhook", configuration.ProtectedWebhookSecret);
        Assert.Equal("https://chessai.local.test", configuration.PublicWebBaseUrl);
        Assert.True(configuration.IsProduction);
    }

    [Theory]
    [InlineData("http://chessai.local.test")]
    [InlineData("https://user:secret@chessai.local.test")]
    [InlineData("https://chessai.local.test/otra-ruta")]
    [InlineData("https://chessai.local.test?secret=value")]
    public void Rejects_an_insecure_or_non_origin_public_url_when_enabled(string url)
    {
        var error = Assert.Throws<DomainException>(() => MercadoPagoConfiguration.Create().Update(true, false, url, "token", "secret", Guid.NewGuid(), DateTimeOffset.UtcNow));

        Assert.Equal("mercadopago.invalid_public_url", error.Code);
    }
}
