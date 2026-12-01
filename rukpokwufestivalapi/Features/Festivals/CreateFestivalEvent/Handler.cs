using System.Collections.Generic;
using System.Threading.Tasks;
using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent;

namespace rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent
{
    [DynamoDBTable("FestivalEvents")]
    public class FestivalEventEntity
    {
        [DynamoDBHashKey]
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

    public class CreateFestivalEventHandler
    {
        private readonly IDynamoDBContext _context;

        public CreateFestivalEventHandler(IDynamoDBContext context)
        {
            _context = context;
        }

        public virtual async Task<CreateFestivalEventResponse> HandleAsync(CreateFestivalEventRequest request)
        {
            // generate id if client didn't provide one
            var id = request.Id != 0 ? request.Id : System.DateTime.UtcNow.Ticks;

            var entity = new FestivalEventEntity
            {
                Id = id,
                Day = request.Day,
                Title = request.Title,
                Category = request.Category,
                Date = request.Date,
                Time = request.Time,
                Location = request.Location,
                Description = request.Description,
                Image = request.Image,
                LongDescription = request.LongDescription,
                Highlights = request.Highlights
            };

            await _context.SaveAsync(entity);

            return new CreateFestivalEventResponse
            {
                Success = true,
                Message = "Event created",
                Id = id
            };
        }
    }
}
