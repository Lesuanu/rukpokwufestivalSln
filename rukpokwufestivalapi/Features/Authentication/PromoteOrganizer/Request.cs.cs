namespace Application.Features.Authentication.PromoteOrganizer;

public record PromoteOrganizerRequest(
    string Email,
    string SecretKey
);
