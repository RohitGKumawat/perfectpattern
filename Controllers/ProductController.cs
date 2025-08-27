using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfectPattern.Data;
using PerfectPattern.Models;
using System.Security.Claims;

public class ProductController : Controller
{
    private readonly ApplicationDbContext _context;

    public ProductController(ApplicationDbContext context)
    {
        _context = context;
    }

    // Product Listing
    public IActionResult Index()
    {
        var products = _context.Products.Include(p => p.Images).ToList();
        return View(products);
    }

    // Product Details
    public IActionResult Details(int id)
    {
        var product = _context.Products
            .Include(p => p.Images)
            .Include(p => p.Comments)
            .FirstOrDefault(p => p.ProductId == id);
        if (product == null) return NotFound();
        return View(product);
    }

    // Add Comment
    [HttpPost]
    [Authorize]
    public IActionResult AddComment(int productId, string content)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
        var comment = new Comment
        {
            ProductId = productId,
            UserId = userId,
            Content = content,
            CreatedAt = DateTime.Now
        };
        _context.Comments.Add(comment);
        _context.SaveChanges();
        return RedirectToAction("Details", new { id = productId });
    }
}