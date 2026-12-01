namespace rukpokwufestivalapi.Features.Pageants.VoteContestant;

public record VoteContestantResponse(
    string ContestantId,
    int Votes,
    int VotesAdded,
    string Message
);
