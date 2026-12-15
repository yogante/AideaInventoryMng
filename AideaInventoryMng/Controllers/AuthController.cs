using Microsoft.AspNetCore.Mvc;

namespace AideaInventoryMng.Controllers
{
    public class AuthController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
