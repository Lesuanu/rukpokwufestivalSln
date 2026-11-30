

using rukpokwufestivalapi.Features.Festivals.CreateFestivalEvent;

namespace rukpokwufestivalapi.Features.Festivals
{
    public static class FestivalEndpoints
    {
        public static IEndpointRouteBuilder MapFestivalEndpoints(
            this IEndpointRouteBuilder app)
        {
            app.MapCreateFestivalEvent();
            //app.MapGetFestivalEvent();
            //app.MapGetFestival();
            //app.MapUpdateFestival();
            //app.MapDeleteFestival();

            return app;
        }
    }
}
