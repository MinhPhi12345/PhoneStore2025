using PhoneStore2025.Models;
using System;
using System.Linq;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class AdminController : Controller
    {
        private PhoneStore2025Entities db = new PhoneStore2025Entities();

        // Kiểm tra quyền truy cập Admin
        private bool IsAdmin()
        {
            // Kiểm tra với chuỗi chuẩn hóa "admin"
            return Session["RoleUser"] != null && Session["RoleUser"].ToString() == "admin";
        }

        // Trang Dashboard
        // ⚠️ HÀM NÀY NÊN ĐƯỢC ĐƠN GIẢN HÓA
        public ActionResult Dashboard()
        {
            string role = Session["RoleUser"] as string;

            if (string.IsNullOrEmpty(role))
            {
                // 1. Session không tồn tại (chưa đăng nhập hoặc Session đã mất)
                return RedirectToAction("Login", "Account"); // Chuyển hướng về trang đăng nhập
            }

            if (role != "Admin") // So sánh với giá trị đã chuẩn hóa ("admin" chữ thường)
            {
                // 2. Có Session nhưng không phải Admin
                return Content("🚫 Bạn không có quyền truy cập!");
            }

            ViewBag.TotalRevenue = db.Orders.Sum(o => o.Total_Amount) ?? 0;
            ViewBag.TotalOrders = db.Orders.Count();
            ViewBag.TotalUsers = db.Users.Count();
            ViewBag.TodayRevenue = db.Orders
                .Where(o => o.Created_At.HasValue && o.Created_At.Value.Day == System.DateTime.Now.Day)
                .Sum(o => o.Total_Amount) ?? 0;

            return View();
        }

        /* =======================================================
        📊 API 1: Trả doanh thu 7 ngày gần nhất
        ======================================================= */
        public JsonResult RevenueLast7Days()
        {
            DateTime today = DateTime.Now.Date;

            var result = Enumerable.Range(0, 7).Select(i =>
            {
                var date = today.AddDays(-i);

                var total = db.Orders
                    .Where(o => o.Created_At.HasValue &&
                                o.Created_At.Value.Year == date.Year &&
                                o.Created_At.Value.Month == date.Month &&
                                o.Created_At.Value.Day == date.Day)
                    .Sum(o => o.Total_Amount) ?? 0;

                return new
                {
                    Date = date.ToString("dd/MM"),
                    Total = total
                };
            })
            .Reverse()
            .ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }


        /* =======================================================
           📈 API 2: Trạng thái đơn hàng
           ======================================================= */
        public JsonResult OrderStatusChart()
        {
            var data = new
            {
                Pending = db.Orders.Count(o => o.Status == "Pending"),
                Confirmed = db.Orders.Count(o => o.Status == "Confirmed"),
                Shipping = db.Orders.Count(o => o.Status == "Shipping"),
                Completed = db.Orders.Count(o => o.Status == "Completed"),
                Cancelled = db.Orders.Count(o => o.Status == "Cancelled")

            };

            return Json(data, JsonRequestBehavior.AllowGet);
        }
        /* =======================================================
           📅 API 3: Doanh thu theo tháng (12 tháng)
           ======================================================= */
        public JsonResult RevenueByMonth()
        {
            var result = Enumerable.Range(1, 12).Select(month =>
            {
                var total = db.Orders
                    .Where(o => o.Created_At.HasValue &&
                                o.Created_At.Value.Month == month &&
                                o.Created_At.Value.Year == DateTime.Now.Year)
                    .Sum(o => o.Total_Amount) ?? 0;

                return new
                {
                    Month = "T" + month,
                    Total = total
                };
            }).ToList();

            return Json(result, JsonRequestBehavior.AllowGet);
        }

    }
}
