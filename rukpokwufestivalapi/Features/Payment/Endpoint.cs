using Microsoft.AspNetCore.Mvc;
using Stripe.Checkout;

namespace rukpokwufestivalapi.Features.Payment
{
    /*
    [ApiController]
    [Route("api/[controller]")]
    public class PaymentsController : ControllerBase
    {
        [HttpPost("create-checkout-session")]
        public ActionResult CreateCheckoutSession([FromBody] CheckOutRequest request)
        {
            // request should contain line items (name, amount, quantity) 
            // and optional customer email from your auth service
            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = request.Items.Select(item => new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = "ngn", // or "ngn" if applicable
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Name
                        },
                        UnitAmount = (long)(item.Price * 100) // Stripe uses cents
                    },
                    Quantity = item.Quantity
                }).ToList(),
                Mode = "payment",
                SuccessUrl = "https://yourfrontend.com/payment/success?session_id={CHECKOUT_SESSION_ID}",
                CancelUrl = "https://yourfrontend.com/payment/cancel",
                // Optional: pre-fill email if user is logged in
                CustomerEmail = request.CustomerEmail
            };

            var service = new SessionService();
            Session session = service.Create(options);

            return Ok(new { url = session.Url });
        }
    }
    */
   
}
