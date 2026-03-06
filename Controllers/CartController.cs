using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Pharmacy.Models;

public class CartController : Controller
{
    private List<CartItem> GetCart()
    {
        var cartData = HttpContext.Session.GetString("Cart");

        if (string.IsNullOrEmpty(cartData))
            return new List<CartItem>();

        return System.Text.Json.JsonSerializer.Deserialize<List<CartItem>>(cartData);
    }

    private void SaveCart(List<CartItem> cart)
    {
        HttpContext.Session.SetString("Cart",
            System.Text.Json.JsonSerializer.Serialize(cart));
    }

    public IActionResult Index()
    {
        var cart = GetCart();
        return View(cart);
    }

    private List<Medicine> LoadData()
    {
        var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/data/medicines.json");
        var json = System.IO.File.ReadAllText(filePath);

        var options = new System.Text.Json.JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        return System.Text.Json.JsonSerializer.Deserialize<List<Medicine>>(json, options);
    }


    public IActionResult AddToCart(int id)
    {
        var product = LoadData().FirstOrDefault(p => p.Id == id);

        if (product == null)
            return NotFound();

        var cart = GetCart();   // 🔥 Load existing cart

        var existingItem = cart.FirstOrDefault(x => x.Id == id);

        if (existingItem != null)
        {
            existingItem.Quantity++;   // increase qty
        }
        else
        {
            cart.Add(new CartItem
            {
                Id = product.Id,
                Name = product.Name,
                Image = product.Image,
                Price = product.PricePerStrip,
                Quantity = 1
            });
        }

        SaveCart(cart);  // 🔥 Save updated cart

        return RedirectToAction("Index");
    }

    public IActionResult Remove(int id)
    {
        var cart = GetCart();

        var item = cart.FirstOrDefault(x => x.Id == id);
        if (item != null)
            cart.Remove(item);

        SaveCart(cart);
        return RedirectToAction("Index");
    }

    public IActionResult Increase(int id)
    {
        var cart = GetCart();

        var item = cart.FirstOrDefault(x => x.Id == id);
        if (item != null)
        {
            item.Quantity++;
        }

        SaveCart(cart);
        return RedirectToAction("Index");
    }


    public IActionResult Decrease(int id)
    {
        var cart = GetCart();

        var item = cart.FirstOrDefault(x => x.Id == id);
        if (item != null)
        {
            item.Quantity--;

            if (item.Quantity <= 0)
                cart.Remove(item);
        }

        SaveCart(cart);
        return RedirectToAction("Index");
    }



}