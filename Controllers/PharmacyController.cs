using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Pharmacy.Models;

namespace Pharmacy.Controllers
{
    public class PharmacyController : Controller
    {
        private List<Medicine> LoadData()
        {
            var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/data/medicines.json");
            var json = System.IO.File.ReadAllText(filePath);

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<List<Medicine>>(json, options);
        }

        public IActionResult Index()
        {
            var products = LoadData();

            var viewModel = new HomeVM
            {
                PopularProducts = products
                    .Where(p => p.Category == "Pain Relief" || p.Category == "Antibiotics")
                    .Take(9)
                    .ToList(),

                NewProducts = products
                    .Where(p => p.Category == "Vitamins & Supplements" || p.Category == "Skin Care")
                    .Take(9)
                    .ToList()
            };

            return View(viewModel);
        }

        public IActionResult Shop(
               string category,
               string brand,
               string sort,
               bool? prescription,
               int page = 1)
        {
            int pageSize = 15;

            var products = LoadData().AsQueryable();

            // 🔹 Category Filter
            if (!string.IsNullOrEmpty(category))
                products = products.Where(p => p.Category == category);

            // 🔹 Brand Filter
            if (!string.IsNullOrEmpty(brand))
                products = products.Where(p => p.Brand == brand);

            // 🔹 Prescription Filter
            if (prescription.HasValue)
                products = products.Where(p => p.PrescriptionRequired == prescription.Value);

            // 🔹 Only show in-stock items
            products = products.Where(p => p.InStock == true);

            // 🔹 Sorting
            switch (sort)
            {
                case "name_asc":
                    products = products.OrderBy(p => p.Name);
                    break;

                case "name_desc":
                    products = products.OrderByDescending(p => p.Name);
                    break;

                case "price_low":
                    products = products.OrderBy(p => p.PricePerStrip);
                    break;

                case "price_high":
                    products = products.OrderByDescending(p => p.PricePerStrip);
                    break;
            }

            var totalProducts = products.Count();

            var pagedProducts = products
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = (int)Math.Ceiling(totalProducts / (double)pageSize);

            ViewBag.Categories = products.Select(x => x.Category).Distinct().ToList();
            ViewBag.Brands = products.Select(x => x.Brand).Distinct().ToList();

            return View(pagedProducts);
        }


        public IActionResult Details(int id)
        {
            var product = LoadData().FirstOrDefault(p => p.Id == id);

            if (product == null)
                return NotFound();

            return View(product);
        }

        public IActionResult About()
        {
            return View();
        }

        public IActionResult Contact()
        {
            return View();
        }




    }
}
