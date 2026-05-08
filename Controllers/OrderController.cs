using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using PhoneStore2025.Models;
using System.Data.Entity;

namespace PhoneStore2025.Controllers
{
    public class OrderController : Controller
    {
        PhoneStore2025Entities db = new PhoneStore2025Entities();
        // GET: Order
        public ActionResult Index(string status = "")
        {
            var orders = db.Orders
                .Include("User")
                .Include("ShipAddress")
                .Include("PaymentMethod")
                .Include("OrderDetails.Product")
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
                orders = orders.Where(o => o.Status == status);

            ViewBag.CurrentStatus = status;
            return View(orders.OrderByDescending(o => o.Created_At).ToList());
        }

        // CHI TIẾT ĐƠN HÀNG CỦA ADMIN – DÙNG _AdminLayout
        public ActionResult Details(int id)
        {
            var order = db.Orders
                .Include("User")
                .Include("ShipAddress")
                .Include("PaymentMethod")
                .Include("Promotion")
                .Include("OrderDetails.Product")
                .FirstOrDefault(o => o.Id == id);

            if (order == null) return HttpNotFound();

            return View(order);
        }

        // CẬP NHẬT TRẠNG THÁI (Pending → Confirmed → Shipping → Completed)
        [HttpPost]
        public ActionResult UpdateStatus(int id, string status)
        {
            var order = db.Orders.Find(id);
            if (order != null)
            {
                order.Status = status;
                db.SaveChanges();
            }
            return RedirectToAction("Index");
        }
    }
}