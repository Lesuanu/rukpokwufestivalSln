namespace rukpokwufestivalapi.Features.PageantEditions;

public record SavePageantEditionRequest(
    string Title,
    string Category,
    int Year,
    string Status,
    string WinnerName,
    string Hometown,
    string Quote,
    string Summary,
    string FullStory,
    List<string> Achievements,
    List<string> Images
);
