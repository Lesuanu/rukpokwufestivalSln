using System.Threading.Tasks;
using Amazon.DynamoDBv2.DataModel;
using rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent;

namespace rukpokwufestivalapi.Features.Festivals.GetFestivalEvent
{
    public class GetFestivalEventHandler
    {
        private readonly IDynamoDBContext _context;

        public GetFestivalEventHandler(IDynamoDBContext context)
        {
            _context = context;
        }

        public virtual async Task<GetFestivalEventResponse?> HandleAsync(GetFestivalEventRequest request)
        {
            var entity = await _context.LoadAsync<FestivalEventEntity>(request.Id);
            if (entity == null) return null;

            return new GetFestivalEventResponse
            {
                Id = entity.Id,
                Day = entity.Day,
                Title = entity.Title,
                Category = entity.Category,
                Date = entity.Date,
                Time = entity.Time,
                Location = entity.Location,
                Description = entity.Description,
                Image = entity.Image,
                LongDescription = entity.LongDescription,
                Highlights = entity.Highlights
            };
        }
    }
}
