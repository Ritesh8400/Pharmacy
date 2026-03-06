using Microsoft.AspNetCore.Mvc;
using Pharmacy.Models;
using Pharmacy.Extensions;
using Razorpay.Api;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

public class CheckoutController : Controller
{
    private readonly IConfiguration _configuration;

    public CheckoutController(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    private List<CartItem> GetCart()
    {
        var cartData = HttpContext.Session.GetString("Cart");

        if (string.IsNullOrEmpty(cartData))
            return new List<CartItem>();

        return JsonSerializer.Deserialize<List<CartItem>>(cartData);
    }

    public IActionResult Index()
    {
        var cart = GetCart();

        if (!cart.Any())
            return RedirectToAction("Index", "Cart");

        return View(cart);
    }

    [HttpPost]
    public IActionResult CreateOrder(
        string firstName,
        string lastName,
        string address,
        string state,
        string zip,
        string email,
        string phone,
        string country,
        string notes)
    {
        try
        {
            var cart = GetCart();

            if (cart == null || !cart.Any())
            {
                return Json(new { success = false, message = "Cart is empty." });
            }

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(address) ||
                string.IsNullOrWhiteSpace(state) ||
                string.IsNullOrWhiteSpace(zip) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(phone))
            {
                return Json(new { success = false, message = "Please fill all required fields." });
            }

            decimal totalAmount = cart.Sum(x => x.Price * x.Quantity);

            var keyId = _configuration["Razorpay:KeyId"];
            var keySecret = _configuration["Razorpay:KeySecret"];

            var client = new RazorpayClient(keyId, keySecret);

            Dictionary<string, object> options = new Dictionary<string, object>();
            options.Add("amount", Convert.ToInt32(totalAmount * 100));
            options.Add("currency", "INR");
            options.Add("receipt", "receipt_" + DateTime.Now.Ticks);
            options.Add("payment_capture", 1);

            Order order = client.Order.Create(options);
            string razorpayOrderId = Convert.ToString(order["id"]);
            var addressData = new
            {
                FirstName = firstName,
                LastName = lastName,
                Address = address,
                State = state,
                Zip = zip,
                Email = email,
                Phone = phone,
                Country = country,
                Notes = notes
            };

            HttpContext.Session.SetObject("CheckoutAddress", addressData);
            HttpContext.Session.SetString("RazorpayOrderId", razorpayOrderId);
            HttpContext.Session.SetString("OrderAmount", totalAmount.ToString());

            return Json(new
            {
                success = true,
                key = keyId,
                amount = Convert.ToInt32(totalAmount * 100),
                orderId = order["id"].ToString(),
                customerName = firstName + " " + lastName,
                email = email,
                phone = phone
            });
        }
        catch (Exception ex)
        {
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult PaymentSuccess(string razorpay_payment_id, string razorpay_order_id, string razorpay_signature)
    {
        try
        {
            var sessionOrderId = HttpContext.Session.GetString("RazorpayOrderId");

            if (string.IsNullOrEmpty(sessionOrderId))
            {
                TempData["Error"] = "Session expired.";
                return RedirectToAction("Index");
            }

            var keySecret = _configuration["Razorpay:KeySecret"];

            bool isValid = VerifySignature(sessionOrderId, razorpay_payment_id, razorpay_signature, keySecret);

            if (!isValid)
            {
                TempData["Error"] = "Payment verification failed.";
                return RedirectToAction("Index");
            }

            var cart = GetCart();
            var addressData = HttpContext.Session.GetString("CheckoutAddress");
            var totalAmount = HttpContext.Session.GetString("OrderAmount");

            var finalOrder = new
            {
                OrderId = sessionOrderId,
                PaymentId = razorpay_payment_id,
                TotalAmount = totalAmount,
                CartItems = cart,
                AddressData = string.IsNullOrEmpty(addressData) ? null : JsonSerializer.Deserialize<object>(addressData)
            };

            HttpContext.Session.SetObject("LastOrder", finalOrder);

            // future simple order history ke liye
            var existingOrdersJson = HttpContext.Session.GetString("MyOrders");
            List<object> myOrders = string.IsNullOrEmpty(existingOrdersJson)
                ? new List<object>()
                : JsonSerializer.Deserialize<List<object>>(existingOrdersJson);

            myOrders.Add(finalOrder);
            HttpContext.Session.SetString("MyOrders", JsonSerializer.Serialize(myOrders));

            // cart clear
            HttpContext.Session.Remove("Cart");
            HttpContext.Session.Remove("CheckoutAddress");
            HttpContext.Session.Remove("RazorpayOrderId");
            HttpContext.Session.Remove("OrderAmount");

            return RedirectToAction("ThankYou");
        }
        catch
        {
            TempData["Error"] = "Something went wrong after payment.";
            return RedirectToAction("Index");
        }
    }

    public IActionResult ThankYou()
    {
        var lastOrder = HttpContext.Session.GetString("LastOrder");

        if (string.IsNullOrEmpty(lastOrder))
            return RedirectToAction("Index", "Home");

        ViewBag.LastOrder = lastOrder;
        return View();
    }

    private bool VerifySignature(string orderId, string paymentId, string signature, string secret)
    {
        var payload = orderId + "|" + paymentId;

        using (var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret)))
        {
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(payload));
            var generatedSignature = BitConverter.ToString(hash).Replace("-", "").ToLower();

            return generatedSignature == signature;
        }
    }
}