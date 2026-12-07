[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

function Require-Text([string]$relativePath, [string]$pattern, [string]$message) {
    $text = Get-Content -Raw (Join-Path $root $relativePath)
    if ($text -notmatch $pattern) { throw $message }
}

Require-Text 'server/Chess.Api/Program.cs' 'AddRateLimiter' 'The API must configure rate limiting.'
Require-Text 'server/Chess.Api/Program.cs' 'rate_limit\.exceeded' 'Framework rate-limit rejections must expose a stable error code.'
Require-Text 'server/Chess.Api/Program.cs' 'correlationId' 'Framework rate-limit rejections must include the request correlation identifier.'
Require-Text 'server/Chess.Api/Infrastructure/AccountRateLimitFilter.cs' 'rate_limit\.exceeded' 'Per-account rate-limit rejections must expose the common error code.'
Require-Text 'server/Chess.Api/Infrastructure/AccountRateLimitFilter.cs' 'correlationId' 'Per-account rate-limit rejections must include the request correlation identifier.'
Require-Text 'server/Chess.Api/Infrastructure/CorrelationIdMiddleware.cs' 'X-Correlation-Id' 'The API correlation header middleware is missing.'
Require-Text 'server/Chess.Api/Infrastructure/ApiExceptionHandler.cs' '"code"' 'Domain API errors must expose a stable code.'
Require-Text 'server/Chess.Api/Infrastructure/ApiExceptionHandler.cs' '"correlationId"' 'Domain API errors must expose the request correlation identifier.'
Require-Text 'server/Chess.Api/Infrastructure/AuditForbiddenWriteAuthorizationHandler.cs' 'JwtAuthenticationFailure\.Resolve' 'API authentication failures must resolve a stable safe code.'
Require-Text 'server/Chess.Api/Infrastructure/AuditForbiddenWriteAuthorizationHandler.cs' 'identity\.access_denied' 'API authorization failures must expose a stable error code.'
Require-Text 'server/Chess.Api/Infrastructure/AuditForbiddenWriteAuthorizationHandler.cs' 'IsApiRequest' 'Typed authorization responses must remain scoped to HTTP API routes, not SignalR negotiation.'
Require-Text 'server/Chess.Api/Program.cs' 'InvalidModelStateResponseFactory' 'Automatic model validation must use the API problem contract.'
Require-Text 'server/Chess.Api/Program.cs' 'request\.validation_failed' 'Automatic model validation must expose a stable error code.'
Require-Text 'server/Chess.Api/Program.cs' 'OnAuthenticationFailed' 'JWT authentication failures must be classified before challenge.'
Require-Text 'server/Chess.Api/Infrastructure/JwtAuthenticationFailure.cs' 'identity\.expired_token' 'Expired JWT responses must have a stable safe code.'
Require-Text 'server/Chess.Api/Infrastructure/JwtAuthenticationFailure.cs' 'identity\.session_revoked' 'Revoked JWT responses must have a stable safe code.'

Write-Output 'Phase 06 backend contract checks passed. This script does not read or write legacy.'
