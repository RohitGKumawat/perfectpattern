using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PerfectPattern.Data;
using PerfectPattern.Models;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace PerfectPattern.Controllers
{
    public class DesignerController : Controller
    {
        private readonly ApplicationDbContext _context;

        public DesignerController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Designer Dashboard: Shows previous and in-progress designs
        public async Task<IActionResult> Index()
        {
            var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var designs = await _context.Designs
                .Include(d => d.Product)
                .Where(d => d.UserId == userId)
                .ToListAsync();

            var previousDesigns = designs.Where(d => d.CreatedAt < DateTime.Now.AddDays(-1)).ToList(); // Example: Older than 1 day
            var inProgressDesigns = designs.Except(previousDesigns).ToList();

            var model = new DesignerViewModel
            {
                PreviousDesigns = previousDesigns,
                InProgressDesigns = inProgressDesigns
            };

            return View(model);
        }
    }

    public class DesignerViewModel
    {
        public List<Design> PreviousDesigns { get; set; }
        public List<Design> InProgressDesigns { get; set; }
    }
}