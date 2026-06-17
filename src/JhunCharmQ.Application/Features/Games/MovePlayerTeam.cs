using MediatR;
using Microsoft.EntityFrameworkCore;
using JhunCharmQ.Application.Common.Interfaces;
using JhunCharmQ.Application.Common.Models;
using JhunCharmQ.Domain.Enums;

namespace JhunCharmQ.Application.Features.Games;

// Move a player who is already in a game to the other team (Team 1 = A, Team 2 = B).
public record MovePlayerTeamCommand(Guid SessionId, Guid GameId, Guid PlayerId, int Team) : IRequest<Result>;

public class MovePlayerTeamHandler(IAppDbContext db, ISessionEventPublisher events)
    : IRequestHandler<MovePlayerTeamCommand, Result>
{
    public async Task<Result> Handle(MovePlayerTeamCommand r, CancellationToken ct)
    {
        if (r.Team is not (1 or 2)) return Result.Failure("Team must be A or B.");

        var game = await db.Games
            .Include(g => g.GamePlayers)
            .FirstOrDefaultAsync(g => g.Id == r.GameId && g.SessionId == r.SessionId && g.Status == GameStatus.InProgress, ct);
        if (game is null) return Result.Failure("No game in progress for this court.");

        var slot = game.GamePlayers.FirstOrDefault(gp => gp.PlayerId == r.PlayerId);
        if (slot is null) return Result.Failure("That player isn't in this game.");

        if (slot.Team == r.Team) return Result.Success(); // already there

        slot.Team = r.Team;
        await db.SaveChangesAsync(ct);

        await events.BoardUpdatedAsync(r.SessionId, ct);
        return Result.Success();
    }
}
