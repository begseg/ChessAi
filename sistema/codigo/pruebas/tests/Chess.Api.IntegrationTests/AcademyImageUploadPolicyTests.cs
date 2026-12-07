using Chess.Api.Infrastructure;
using Microsoft.AspNetCore.Http;

namespace Chess.Api.IntegrationTests;

public sealed class AcademyImageUploadPolicyTests
{
    [Theory]
    [InlineData("image/png", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, ".png")]
    [InlineData("image/jpeg", new byte[] { 255, 216, 255, 224 }, ".jpg")]
    [InlineData("image/webp", new byte[] { 82, 73, 70, 70, 0, 0, 0, 0, 87, 69, 66, 80 }, ".webp")]
    public void ExtensionFor_AcceptsMatchingRecognizedSignatures(string mime, byte[] content, string extension)
    {
        Assert.Equal(extension, AcademyImageUploadPolicy.ExtensionFor(mime, content));
    }

    [Fact]
    public void ExtensionFor_RejectsMimeSpoofingAndUnknownContent()
    {
        Assert.Throws<BadHttpRequestException>(() => AcademyImageUploadPolicy.ExtensionFor("image/jpeg", new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        Assert.Throws<BadHttpRequestException>(() => AcademyImageUploadPolicy.ExtensionFor("image/png", "not-an-image"u8));
    }
}
