using Microsoft.AspNetCore.Mvc;

namespace AutenticacionSegura.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }
}