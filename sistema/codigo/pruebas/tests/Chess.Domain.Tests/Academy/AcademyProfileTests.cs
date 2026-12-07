using Chess.Domain.Academy;
using Chess.Domain.Common;

namespace Chess.Domain.Tests.Academy;

public sealed class AcademyProfileTests
{
    [Fact]
    public void Creates_an_academy_with_legacy_profile_fields_without_storing_media_bytes()
    {
        var academy = Chess.Domain.Academy.Academy.Create("000001", "Academia ChessFace", "Formación", Guid.NewGuid(), Guid.NewGuid(), "https://chessface.local", "51999999999", "info@chessface.local", "+51 999 999 999", DateTimeOffset.UtcNow);

        academy.SetMedia($"/uploads/academies/{academy.Id:N}/logo.png", $"/uploads/academies/{academy.Id:N}/banner.webp", DateTimeOffset.UtcNow);

        Assert.Equal("https://chessface.local/", academy.WebsiteUrl);
        Assert.Equal("https://chessface.local/", academy.PublicWebsiteUrl);
        Assert.Equal($"/uploads/academies/{academy.Id:N}/logo.png", academy.LogoPath);
        Assert.Equal($"/uploads/academies/{academy.Id:N}/banner.webp", academy.BannerPath);
        Assert.Equal(academy.LogoPath, academy.PublicLogoPath);
        Assert.Equal(academy.BannerPath, academy.PublicBannerPath);
    }

    [Fact]
    public void Rejects_an_external_media_path()
    {
        var academy = Chess.Domain.Academy.Academy.Create("000001", "Academia ChessFace", null, Guid.NewGuid(), null, null, null, null, null, DateTimeOffset.UtcNow);

        var error = Assert.Throws<DomainException>(() => academy.SetMedia("https://untrusted.example/logo.png", null, DateTimeOffset.UtcNow));

        Assert.Equal("academy.invalid_logo_path", error.Code);
    }

    [Fact]
    public void Rejects_media_for_another_academy_or_an_unmanaged_file_name()
    {
        var academy = Chess.Domain.Academy.Academy.Create("000001", "Academia ChessFace", null, Guid.NewGuid(), null, null, null, null, null, DateTimeOffset.UtcNow);

        var foreignPath = $"/uploads/academies/{Guid.NewGuid():N}/logo.png";
        var foreignError = Assert.Throws<DomainException>(() => academy.SetMedia(foreignPath, null, DateTimeOffset.UtcNow));
        var arbitraryError = Assert.Throws<DomainException>(() => academy.SetMedia(null, $"/uploads/academies/{academy.Id:N}/marketing.png", DateTimeOffset.UtcNow));

        Assert.Equal("academy.invalid_logo_path", foreignError.Code);
        Assert.Equal("academy.invalid_banner_path", arbitraryError.Code);
    }

    [Fact]
    public void Rejects_a_website_with_embedded_credentials()
    {
        var error = Assert.Throws<DomainException>(() => Chess.Domain.Academy.Academy.Create("000001", "Academia ChessFace", null, Guid.NewGuid(), null, "https://operator:secret@example.test/private", null, null, null, DateTimeOffset.UtcNow));

        Assert.Equal("academy.invalid_website", error.Code);
    }

    [Fact]
    public void Suppresses_an_unmanaged_historic_country_flag_path()
    {
        var country = ReferenceCountry.Create("PE", "Perú", "https://legacy.example.test/flags/pe.png");

        Assert.Equal("https://legacy.example.test/flags/pe.png", country.FlagImagePath);
        Assert.Null(country.PublicFlagImagePath);
    }

    [Fact]
    public void Updates_the_country_name_and_state_without_changing_its_legacy_code()
    {
        var country = ReferenceCountry.Create("000001", "Perú");

        country.Update("República del Perú", $"/uploads/countries/{country.Id:D}/flag.webp");
        country.SetActive(false);

        Assert.Equal("000001", country.Code);
        Assert.Equal("República del Perú", country.Name);
        Assert.Equal($"/uploads/countries/{country.Id:D}/flag.webp", country.PublicFlagImagePath);
        Assert.False(country.IsActive);
    }
}
