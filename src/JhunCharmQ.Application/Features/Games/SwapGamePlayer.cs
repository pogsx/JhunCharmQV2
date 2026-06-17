using MediatR;
using Microsoft.EntityFrameworkCore;
using JhunCharmQ.Application.Common.Interfaces;
using JhunCharmQ.Application.Common.Models;
using JhunCharmQ.Domain.Enums;

namespace JhunCharmQ.Application.Features.Games;

// Swap a player who is currently playing on a court for a waiting player.
public record SwapGamePlayerCommand(Guid SessionId, Guid GameId, Guid OutPlayerId, Guid InPlayerId) : IRequest<Result>;

public class SwapGamePlayerHandler(IAppDbContext db, IClock clock, ISessionEventPublisher events)
    : IRequestHandler<SwapGamePlayerCommand, Result>
{
    public async Task<Result> Handle(SwapGamePlayerCommand r, CancellationToken ct)
    {
        if (r.OutPlayerId == r.InPlayerId) return Result.Failure("Pick a different player to bring in.");

        var game = await db.Games
            .Include(g => g.GamePlayers)
            .FirstOrDefaultAsync(g => g.Id == r.GameId && g.SessionId == r.SessionId && g.Status == GameStatus.InProgress, ct);
        if (game is null) return Result.Failure("No game in progress for this court.");

        var slot = game.GamePlayers.FirstOrDefault(gp => gp.PlayerId == r.OutPlayerId);
        if (slot is null) return Result.Failure("That player isn't in this game.");

        var outPlayer = await db.Players.FirstOrDefaultAsync(p => p.Id == r.OutPlayerId, ct);
        var inPlayer = await db.Players.FirstOrDefaultAsync(p => p.Id == r.InPlayerId && p.SessionId == r.SessionId, ct);
        if (outPlayer is null || inPlayer is null) return Result.Failure("Player not found.");
        if (inPlayer.State != PlayerState.Waiting) return Result.Failure("The incoming player must be waiting.");

        var now = clock.UtcNow;

        await using var tx = await db.Database.BeginTransactionAsync(ct);

        // The incoming player takes the same team slot.
        slot.PlayerId = inPlayer.Id;

        inPlayer.State = PlayerState.Playing;
        inPlayer.WaitStartedAt = null;
        inPlayer.WaitAccumulatedSeconds = 0;

        // The outgoing player returns to the waiting queue.
        outPlayer.State = PlayerState.Waiting;
        outPlayer.WaitStartedAt = now;
        outPlayer.WaitAccumulatedSeconds = 0;

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);

        await events.BoardUpdatedAsync(r.SessionId, ct);
        await events.QueueUpdatedAsync(r.SessionId, ct);
        return Result.Success();
    }
}
