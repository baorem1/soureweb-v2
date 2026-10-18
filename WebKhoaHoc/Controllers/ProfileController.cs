using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebKhoaHoc.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using WebKhoaHoc.Models;

namespace WebKhoaHoc.Controllers
{
    [Authorize]
    public class ProfileController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProfileController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> KhoaHocCuaToi()
        {
            var user = await _userManager.GetUserAsync(User);
            var myCourses = _context.DangKyKhoaHocs
                .Include(d => d.KhoaHoc)
                .Where(d => d.UserId == user.Id)
                .ToList();

            return View(myCourses);
        }
    }
}