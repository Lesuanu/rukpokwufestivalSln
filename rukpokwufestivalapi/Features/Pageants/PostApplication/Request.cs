namespace rukpokwufestivalapi.Features.Pageants.PostApplication;

public record SubmitPageantRequest(
    string Category,
    string FullName,
    string Email,
    string Phone,
    int Age,
    string Statement,
    List<string>? Images,
    bool AgreeToTerms
);