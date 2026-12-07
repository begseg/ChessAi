using Chess.Application.Games;
using Chess.Domain.Common;
using Microsoft.Extensions.Options;

namespace Chess.Infrastructure.Games;

public sealed class ChessAnalysisOptions
{
    public const string SectionName = "ChessAnalysis";
    public int MaximumConcurrentRequests { get; init; } = 2;
    public int TimeoutMilliseconds { get; init; } = 750;
    public int MaximumCandidateLines { get; init; } = 5;
    public string EngineProfile { get; init; } = "DeterministicMaterialV1";
}

public sealed class ChessAnalysisOptionsValidator : IValidateOptions<ChessAnalysisOptions>
{
    public ValidateOptionsResult Validate(string? name, ChessAnalysisOptions options) =>
        options.MaximumConcurrentRequests is < 1 or > 16 || options.TimeoutMilliseconds is < 50 or > 10_000 || options.MaximumCandidateLines is < 1 or > 5 || string.IsNullOrWhiteSpace(options.EngineProfile)
            ? ValidateOptionsResult.Fail("ChessAnalysis must define safe concurrency, timeout, line-limit and profile values.")
            : ValidateOptionsResult.Success;
}

/// <summary>Bounded, cooperative analysis boundary. It intentionally does not start a native engine.</summary>
public sealed class ChessAnalysisService(IChessRulesEngine rulesEngine, IOptions<ChessAnalysisOptions> options) : IChessAnalysisService, IDisposable
{
    private readonly ChessAnalysisOptions _options = options.Value;
    private readonly SemaphoreSlim _admission = new(options.Value.MaximumConcurrentRequests, options.Value.MaximumConcurrentRequests);

    public async Task<ChessPositionAnalysisResult> AnalyzeAsync(string fen, int maximumLines, CancellationToken cancellationToken)
    {
        if (maximumLines > _options.MaximumCandidateLines)
            throw new DomainException("chess.analysis_limit_exceeded", "The requested analysis line limit exceeds the configured profile.");
        using var bounded = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bounded.CancelAfter(TimeSpan.FromMilliseconds(_options.TimeoutMilliseconds));
        try
        {
            await _admission.WaitAsync(bounded.Token);
            try { return rulesEngine.AnalyzePosition(fen, maximumLines, bounded.Token); }
            finally { _admission.Release(); }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new DomainException("chess.analysis_timeout", "The analysis profile reached its execution limit.");
        }
    }

    public void Dispose() => _admission.Dispose();
}
