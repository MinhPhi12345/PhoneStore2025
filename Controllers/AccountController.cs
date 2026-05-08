using PhoneStore2025.Models;
using System;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.UI.WebControls;

namespace PhoneStore2025.Controllers
{
    public class AccountController : Controller
    {
        private PhoneStore2025Entities database = new PhoneStore2025Entities();

        // GET: Đăng ký
        public ActionResult Register()
        {
            return View();
        }

        // POST: Đăng ký - Hỗ trợ cả Form truyền từng field và Model
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Register(FormCollection form, User user = null)
        {
            // Lấy dữ liệu từ Form (ưu tiên) hoặc từ Model binding
            string fullName = form["fullName"] ?? (user?.FullName);
            string email = form["email"] ?? (user?.Email);
            string password = form["password"] ?? (user?.Password);
            string confirmPassword = form["confirmPassword"];

            // Validate bắt buộc
            if (string.IsNullOrWhiteSpace(fullName) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng điền đầy đủ thông tin!";
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            if (database.Users.Any(u => u.Email == email.Trim()))
            {
                ViewBag.Error = "Email này đã được đăng ký!";
                return View();
            }

            // Tạo user mới
            var newUser = new User
            {
                FullName = fullName.Trim(),
                Email = email.Trim().ToLower(),
                Password = password, // Sau này bạn nên băm bằng BCrypt
                RoleUser = "Customer",
                Created_At = DateTime.Now
            };

            try
            {
                database.Users.Add(newUser);
                database.SaveChanges();

                TempData["Success"] = "Đăng ký thành công! Bạn có thể đăng nhập ngay.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Có lỗi xảy ra, vui lòng thử lại sau!";
                System.Diagnostics.Debug.WriteLine("Lỗi đăng ký: " + ex.Message);
                return View();
            }
        }

        // GET: Đăng nhập
        public ActionResult Login()
        {
            ViewBag.Message = TempData["Success"] ?? TempData["Message"];
            return View();
        }

        // POST: Đăng nhập
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Login(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
            {
                ViewBag.Error = "Vui lòng nhập email và mật khẩu!";
                return View();
            }

            var user = database.Users
                .FirstOrDefault(u => u.Email == email.Trim().ToLower() && u.Password == password);

            if (user != null)
            {
                Session["UserID"] = user.Id;
                Session["UserName"] = user.FullName;
                Session["RoleUser"] = user.RoleUser;
                Session["User"] = user;

                if (user.RoleUser != null && user.RoleUser.ToLower().Contains("admin"))
                    return RedirectToAction("Dashboard", "Admin");

                return RedirectToAction("About", "Home");
            }

            ViewBag.Error = "Sai email hoặc mật khẩu!";
            return View();
        }

        public ActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ForgotPassword(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                ViewBag.Error = "Vui lòng nhập email!";
                return View();
            }

            var user = database.Users.FirstOrDefault(u => u.Email == email.Trim().ToLower());
            if (user != null)
            {
                ViewBag.Message = "Link đặt lại mật khẩu đã được gửi đến email của bạn (giả lập).";
            }
            else
            {
                ViewBag.Error = "Không tìm thấy tài khoản với email này!";
            }
            return View();
        }

        public ActionResult Logout()
        {
            Session.Clear();
            Session.Abandon();
            return RedirectToAction("About", "Home");
        }
    }
}