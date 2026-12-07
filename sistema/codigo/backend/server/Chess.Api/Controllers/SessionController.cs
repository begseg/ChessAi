using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Chess.Api.Infrastructure;
using Chess.Application.Abstractions;
using Chess.Application.Identity;
using Chess.Contracts.V1;
using Chess.Domain.Common;
using Chess.Domain.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Chess.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/session")]
public sealed class SessionController(IIdentityStore identityStore, AuthenticationService authenticationService, IRatingService ratingService, IProfileDashboardService profileDashboard, ISocialService socialService, IWebHostEnvironment environment, ILogger<SessionController> logger) : ControllerBase
{
    private const long MaximumAvatarBytes = 10 * 1024 * 1024;
    private const long MaximumAvatarRequestBytes = MaximumAvatarBytes + (64 * 1024);
    private static readonly Action<ILogger, Guid, Exception?> ObsoleteAvatarCleanupFailed = LoggerMessage.Define<Guid>(
        LogLevel.Warning,
        new EventId(5101, "ObsoleteAvatarCleanupFailed"),
        "Could not remove obsolete managed avatar for actor {ActorUserId}; the current avatar remains durable.");
    [HttpGet]
    public async Task<ActionResult<UserSessionDto>> Get(CancellationToken cancellationToken)
    {
        var subject = User.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (!Guid.TryParse(subject, out var userId))
        {
            return Unauthorized();
        }

        var user = await identityStore.FindUserByIdAsync(userId, cancellationToken);
        if (user is null || !user.IsActive)
        {
            return Unauthorized();
        }

        return Ok(new UserSessionDto(
            user.Id,
            user.Email,
            user.DisplayName,
            user.Roles.Select(item => SystemRoleCompatibility.CanonicalName(item.Role)).Distinct(StringComparer.Ordinal).OrderBy(item => item, StringComparer.Ordinal).ToArray(),
            user.PublicAvatarUrl,
            user.UserName));
    }

    [HttpPut("profile")]
    public Task<UserSessionDto> UpdateProfile(UpdateProfileRequest request, CancellationToken cancellationToken) => authenticationService.UpdateProfileAsync(Actor(), request, cancellationToken);
    [HttpPost("email-change-requests")]
    public async Task<IActionResult> RequestEmailChange(RequestEmailChangeRequest request, CancellationToken cancellationToken) { await authenticationService.RequestEmailChangeAsync(Actor(), request, cancellationToken); return Accepted(); }

    [HttpPost("avatar")]
    [RequestSizeLimit(MaximumAvatarRequestBytes)]
    [EnableRateLimiting("media-image-upload")]
    public async Task<ActionResult<UserSessionDto>> UploadAvatar([FromForm] AvatarUploadRequest request, CancellationToken cancellationToken)
    {
        var image = await AcademyImageUploadPolicy.ReadAsync(request.Avatar, MaximumAvatarBytes, cancellationToken)
            ?? throw new BadHttpRequestException("An avatar image is required.");
        var actor = Actor();
        var existing = await identityStore.FindUserByIdAsync(actor, cancellationToken)
            ?? throw new UnauthorizedAccessException();
        var previousAvatarPath = existing.AvatarUrl;
        var path = await SaveAvatarAsync(actor, image, cancellationToken);
        UserSessionDto updated;
        try { updated = await authenticationService.UpdateAvatarAsync(actor, path, cancellationToken); }
        catch
        {
            DeleteManagedAvatar(actor, path);
            throw;
        }
        DeleteManagedAvatar(actor, previousAvatarPath, path);
        return Ok(updated);
    }

    [HttpDelete("avatar")]
    public async Task<ActionResult<UserSessionDto>> RemoveAvatar(CancellationToken cancellationToken)
    {
        var actor = Actor();
        var existing = await identityStore.FindUserByIdAsync(actor, cancellationToken)
            ?? throw new UnauthorizedAccessException();
        var previousAvatarPath = existing.AvatarUrl;
        var updated = await authenticationService.RemoveAvatarAsync(actor, cancellationToken);
        DeleteManagedAvatar(actor, previousAvatarPath);
        return Ok(updated);
    }

    [HttpGet("preferences")]
    public Task<UserPreferencesDto> Preferences(CancellationToken cancellationToken) => authenticationService.GetPreferencesAsync(Actor(), cancellationToken);

    [HttpPut("preferences")]
    public Task<UserPreferencesDto> UpdatePreferences(UpdateUserPreferencesRequest request, CancellationToken cancellationToken) => authenticationService.UpdatePreferencesAsync(Actor(), request, cancellationToken);

    [HttpGet("rating")]
    public Task<PersonalRatingDto> Rating(CancellationToken cancellationToken) => ratingService.GetPersonalStandardRatingAsync(Actor(), cancellationToken);

    [HttpGet("rating/history")]
    public Task<IReadOnlyCollection<PersonalRatingChangeDto>> RatingHistory(CancellationToken cancellationToken) => ratingService.ListPersonalStandardHistoryAsync(Actor(), cancellationToken);

    [HttpGet("dashboard")]
    public Task<ProfileDashboardDto> Dashboard(CancellationToken cancellationToken) => profileDashboard.GetOwnDashboardAsync(Actor(), cancellationToken);

    [HttpGet("friends")]
    public Task<IReadOnlyCollection<FriendDto>> Friends(CancellationToken cancellationToken) => socialService.ListFriendsAsync(Actor(), cancellationToken);

    [HttpGet("friends/candidates")]
    public Task<FriendCandidatePageDto> FriendCandidates([FromQuery] string? search, [FromQuery] int page = 1, [FromQuery] int pageSize = 10, CancellationToken cancellationToken = default) => socialService.ListCandidatesAsync(Actor(), search, page, pageSize, cancellationToken);

    [HttpGet("friend-requests")]
    public Task<IReadOnlyCollection<FriendRequestDto>> FriendRequests(CancellationToken cancellationToken) => socialService.ListFriendRequestsAsync(Actor(), cancellationToken);

    [HttpPost("friend-requests")]
    public Task<FriendRequestDto> SendFriendRequest(AddFriendRequest request, CancellationToken cancellationToken) => socialService.SendFriendRequestAsync(Actor(), request, cancellationToken);

    [HttpPost("friend-requests/{requestId:guid}/accept")]
    public Task<FriendDto> AcceptFriendRequest(Guid requestId, CancellationToken cancellationToken) => socialService.AcceptFriendRequestAsync(Actor(), requestId, cancellationToken);

    [HttpPost("friend-requests/{requestId:guid}/decline")]
    public async Task<IActionResult> DeclineFriendRequest(Guid requestId, CancellationToken cancellationToken)
    {
        await socialService.DeclineFriendRequestAsync(Actor(), requestId, cancellationToken);
        return NoContent();
    }

    [HttpDelete("friends/{friendUserId:guid}")]
    public async Task<IActionResult> RemoveFriend(Guid friendUserId, CancellationToken cancellationToken)
    {
        await socialService.RemoveFriendAsync(Actor(), friendUserId, cancellationToken);
        return NoContent();
    }

    [HttpPost("challenge-blocks/{blockedUserId:guid}")]
    public async Task<IActionResult> BlockChallengePlayer(Guid blockedUserId, CancellationToken cancellationToken)
    {
        var actor = Actor();
        if (blockedUserId == actor) throw new DomainException("challenge.invalid_block", "You cannot block yourself.");
        var target = await identityStore.FindUserByIdAsync(blockedUserId, cancellationToken);
        if (target is null || !target.IsActive) throw new DomainException("challenge.player_unavailable", "The selected player is not available.");
        if (!await identityStore.IsChallengeBlockedAsync(actor, blockedUserId, cancellationToken))
        {
            await identityStore.AddChallengeBlockAsync(UserChallengeBlock.Create(actor, blockedUserId, DateTimeOffset.UtcNow), cancellationToken);
            await identityStore.SaveChangesAsync(cancellationToken);
        }
        return NoContent();
    }

    [HttpDelete("challenge-blocks/{blockedUserId:guid}")]
    public async Task<IActionResult> UnblockChallengePlayer(Guid blockedUserId, CancellationToken cancellationToken)
    {
        await identityStore.RemoveChallengeBlockAsync(Actor(), blockedUserId, cancellationToken);
        return NoContent();
    }

    private Guid Actor() => Guid.Parse(User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? throw new UnauthorizedAccessException());

    private async Task<string> SaveAvatarAsync(Guid actor, ValidatedImageUpload image, CancellationToken cancellationToken)
    {
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var directory = Path.Combine(webRoot, "uploads", "avatars", actor.ToString("N"));
        Directory.CreateDirectory(directory);
        var fileName = $"avatar-{Guid.NewGuid():N}{image.Extension}";
        var destination = Path.Combine(directory, fileName);
        var temporary = Path.Combine(directory, $".{Guid.NewGuid():N}.upload");
        try
        {
            await System.IO.File.WriteAllBytesAsync(temporary, image.Content, cancellationToken);
            System.IO.File.Move(temporary, destination, overwrite: true);
            return $"/uploads/avatars/{actor:N}/{fileName}";
        }
        finally
        {
            if (System.IO.File.Exists(temporary)) System.IO.File.Delete(temporary);
        }
    }

    private void DeleteManagedAvatar(Guid actor, string? publicPath, string? replacementPath = null)
    {
        if (string.IsNullOrWhiteSpace(publicPath) || string.Equals(publicPath, replacementPath, StringComparison.Ordinal)) return;
        var prefix = $"/uploads/avatars/{actor:N}/";
        if (!publicPath.StartsWith(prefix, StringComparison.Ordinal)) return;
        var fileName = publicPath[prefix.Length..];
        if (fileName.IndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, '/', '\\']) >= 0) return;
        var webRoot = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
        var candidate = Path.Combine(webRoot, "uploads", "avatars", actor.ToString("N"), fileName);
        try
        {
            if (System.IO.File.Exists(candidate)) System.IO.File.Delete(candidate);
        }
        catch (IOException exception)
        {
            ObsoleteAvatarCleanupFailed(logger, actor, exception);
        }
        catch (UnauthorizedAccessException exception)
        {
            ObsoleteAvatarCleanupFailed(logger, actor, exception);
        }
    }
}

public sealed class AvatarUploadRequest { public IFormFile? Avatar { get; init; } }
