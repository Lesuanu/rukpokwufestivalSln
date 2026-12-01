namespace rukpokwufestivalapi.Features.Pageants.VoteContestant;

public record VoteContestantRequest(
    string Reference,
    int VoteCount
);
