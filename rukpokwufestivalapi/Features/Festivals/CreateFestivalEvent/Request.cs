using System.Collections.Generic;

namespace rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent
{
    public class CreateFestivalEventRequest
    {
        // Use a long for server-generated identifiers; client can ignore and use returned id
        public long Id { get; set; }
        public int Day { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public string Date { get; set; } = string.Empty;
        public string Time { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string? LongDescription { get; set; }
        public List<string>? Highlights { get; set; }
    }
}
