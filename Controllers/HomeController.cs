using PhoneStore2025.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Web;
using System.Web.Mvc;
namespace PhoneStore2025.Controllers
{
    public class HomeController : Controller
    {
        PhoneStore2025Entities db = new PhoneStore2025Entities();
        public ActionResult About()
        {
            try
            {
                var allProducts = db.Products
                    .Include(p => p.Brand)
                    .Include(p => p.Category)
                    .OrderByDescending(p => p.Created_At)
                    .ToList();

                var banners = db.Banners
                    .Where(x => x.Is_Active == true && x.Position == "main")
                    .OrderBy(x => x.Sort_Order)
                    .ToList();
                ViewBag.Banners = banners;

                return View(allProducts);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine("LỖI ABOUT: " + ex.Message);
                return View(new List<Product>());
            }
        }

        public ActionResult Contact()
        {
            return View();
        }
    }
}