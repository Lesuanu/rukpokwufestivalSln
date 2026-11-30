namespace rukpokwufestivalapi.Features.PageantEditions;

public record PageantEditionResponse(
    string Id,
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
    List<string> Images,
    DateTime CreatedAt
);
