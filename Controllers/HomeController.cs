using Microsoft.AspNetCore.Mvc;
using PerfectPattern.Data;
using PerfectPattern.Models;
using System.Diagnostics;

namespace PerfectPattern.Controllers
{
    public class HomeController : Controller
    {
        private readonly ApplicationDbContext _context;

        public HomeController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Homepage: Displays featured products and welcome message
        public IActionResult Index()
        {
            var featuredProducts = _context.Products
                .Take(6) // Display 6 featured products
                .ToList();
            return View(featuredProducts);
        }

        // About page: Information about PerfectPattern
        public IActionResult About()
        {
            return View();
        }

        // Contact page: Basic contact information
        public IActionResult Contact()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}