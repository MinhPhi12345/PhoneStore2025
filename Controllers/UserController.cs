using PhoneStore2025.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class UserController : Controller
    {
        private PhoneStore2025Entities db = new PhoneStore2025Entities();

        private bool IsLoggedIn()
        {
            return Session["UserID"] != null;
        }

        private int GetCurrentUserId()
        {
            return (int)Session["UserID"];
        }

        // ===== ADMIN ACTIONS =====

        // GET: User/Index (Admin only)
        public ActionResult Index()
        {
            var users = db.Users.ToList();
            return View(users);
        }

        // GET: User/Create (Admin only)
        public ActionResult Create()
        {
            return View();
        }

        // POST: User/Create (Admin only)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(User model)
        {
            ModelState.Remove("Orders");
            ModelState.Remove("Reviews");
            ModelState.Remove("CartItems");
            ModelState.Remove("ShipAddresses");

            if (ModelState.IsValid)
            {
                try
                {
                    model.Created_At = DateTime.Now;
                    model.RoleUser = "Customer"; // Default role

                    db.Users.Add(model);
                    db.SaveChanges();

                    TempData["Success"] = "Thêm người dùng thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                }
            }

            return View(model);
        }

        // GET: User/Delete (Admin only)
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }

            User user = db.Users.Find(id);

            if (user == null)
            {
                return HttpNotFound();
            }

            // Đếm số lượng dữ liệu liên quan
            ViewBag.RelatedDataCount = user.Orders.Count + user.Reviews.Count + user.CartItems.Count;

            return View(user);
        }

        // POST: User/Delete (Admin only)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            try
            {
                User user = db.Users.Find(id);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy người dùng để xóa.";
                    return RedirectToAction("Index");
                }

                db.Users.Remove(user);
                db.SaveChanges();

                TempData["Success"] = $"Đã xóa người dùng: {user.FullName} (ID: {user.Id}) thành công.";
                return RedirectToAction("Index");
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = "Không thể xóa người dùng này vì họ đang có các giao dịch, đơn hàng hoặc dữ liệu liên quan khác trong hệ thống.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Đã xảy ra lỗi: " + ex.Message;
                return RedirectToAction("Index");
            }
        }

        // ===== USER PROFILE ACTIONS =====

        // GET: User/Details - Dashboard người dùng
        public ActionResult Details()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();
                var user = db.Users.Find(userId);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy thông tin người dùng!";
                    return RedirectToAction("Login", "Account");
                }

                // Lấy thống kê đơn hàng
                var orders = db.Orders.Where(o => o.UserID == userId).ToList();

                var today = DateTime.Today;
                ViewBag.TodayRevenue = orders
                    .Where(o => o.Created_At.HasValue && o.Created_At.Value.Date == today)
                    .Sum(o => o.Total_Amount ?? 0);

                ViewBag.TotalRevenue = orders.Sum(o => o.Total_Amount ?? 0);
                ViewBag.TotalOrders = orders.Count;

                // Thống kê theo trạng thái
                ViewBag.PendingOrders = orders.Count(o => o.Status == "Pending");
                ViewBag.ProcessingOrders = orders.Count(o => o.Status == "Processing");
                ViewBag.ShippingOrders = orders.Count(o => o.Status == "Shipping");
                ViewBag.CompletedOrders = orders.Count(o => o.Status == "Completed");

                return View(user);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Login", "Account");
            }
        }

        // GET: User/EditProfile
        public ActionResult EditProfile()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();
                var user = db.Users.Find(userId);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy thông tin người dùng!";
                    return RedirectToAction("Details");
                }

                return View(user);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Details");
            }
        }

        // POST: User/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult EditProfile(string FullName, string Email, string Phone, string Address)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();

                // Validation
                if (string.IsNullOrWhiteSpace(FullName))
                {
                    TempData["Error"] = "Họ tên không được để trống!";
                    return RedirectToAction("EditProfile");
                }

                if (string.IsNullOrWhiteSpace(Email))
                {
                    TempData["Error"] = "Email không được để trống!";
                    return RedirectToAction("EditProfile");
                }

                // Kiểm tra email hợp lệ
                if (!IsValidEmail(Email))
                {
                    TempData["Error"] = "Email không hợp lệ!";
                    return RedirectToAction("EditProfile");
                }

                // Lấy user từ database
                var user = db.Users.Find(userId);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy người dùng!";
                    return RedirectToAction("Details");
                }

                // Kiểm tra email trùng (nếu thay đổi)
                if (user.Email != Email.Trim())
                {
                    var emailExists = db.Users.Any(u => u.Email == Email.Trim() && u.Id != userId);
                    if (emailExists)
                    {
                        TempData["Error"] = "Email này đã được sử dụng bởi người dùng khác!";
                        return RedirectToAction("EditProfile");
                    }
                }

                // Update thông tin
                user.FullName = FullName.Trim();
                user.Email = Email.Trim();
                user.Phone = Phone?.Trim();
                user.Address = Address?.Trim();

                // Lưu vào database
                db.Entry(user).State = EntityState.Modified;
                db.SaveChanges();

                // Cập nhật Session
                Session["FullName"] = user.FullName;
                Session["Email"] = user.Email;

                TempData["Success"] = "Cập nhật thông tin thành công!";
                return RedirectToAction("Details");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("EditProfile");
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
        // GET: User/ChangePassword
        public ActionResult ChangePassword()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // POST: User/ChangePassword
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();

                // Validation
                if (string.IsNullOrWhiteSpace(oldPassword))
                {
                    TempData["Error"] = "Vui lòng nhập mật khẩu hiện tại!";
                    return View();
                }

                if (string.IsNullOrWhiteSpace(newPassword))
                {
                    TempData["Error"] = "Vui lòng nhập mật khẩu mới!";
                    return View();
                }

                if (newPassword.Length < 6)
                {
                    TempData["Error"] = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                    return View();
                }

                if (newPassword != confirmPassword)
                {
                    TempData["Error"] = "Mật khẩu xác nhận không khớp!";
                    return View();
                }

                // Lấy user từ database
                var user = db.Users.Find(userId);

                if (user == null)
                {
                    TempData["Error"] = "Không tìm thấy người dùng!";
                    return View();
                }

                // Kiểm tra mật khẩu cũ
                if (user.Password != oldPassword)
                {
                    TempData["Error"] = "Mật khẩu hiện tại không đúng!";
                    return View();
                }

                // Cập nhật mật khẩu mới
                user.Password = newPassword;

                // Lưu vào database
                db.Entry(user).State = EntityState.Modified;
                db.SaveChanges();

                TempData["Success"] = "Đổi mật khẩu thành công!";
                return RedirectToAction("Details");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return View();
            }
        }

        // GET: User/Orders
        public ActionResult Orders()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();
                var orders = db.Orders
                    .Include(o => o.OrderDetails.Select(od => od.Product.Brand))
                    .Include(o => o.ShipAddress)
                    .Where(o => o.UserID == userId)
                    .OrderByDescending(o => o.Created_At)
                    .ToList();

                return View(orders);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Details");
            }
        }

        // GET: User/Reviews
        public ActionResult Reviews()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();
                var reviews = db.Reviews
                    .Include(r => r.Product.Brand)
                    .Where(r => r.UserID == userId && r.ParentID == null)
                    .OrderByDescending(r => r.Created_At)
                    .ToList();

                return View(reviews);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Details");
            }
        }

        // GET: User/Addresses
        public ActionResult Addresses()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                int userId = GetCurrentUserId();
                var addresses = db.ShipAddresses
                    .Where(a => a.UserID == userId)
                    .OrderByDescending(a => a.AddressID)
                    .ToList();

                return View(addresses);
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Details");
            }
        }

        // POST: User/DeleteAddress (DÙNG FORM SUBMIT)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteAddress(int id)
        {
            try
            {
                if (!IsLoggedIn())
                {
                    TempData["Error"] = "Vui lòng đăng nhập!";
                    return RedirectToAction("Login", "Account");
                }

                int userId = GetCurrentUserId();

                var address = db.ShipAddresses
                    .FirstOrDefault(a => a.AddressID == id && a.UserID == userId);

                if (address == null)
                {
                    TempData["Error"] = "Không tìm thấy địa chỉ hoặc bạn không có quyền xóa!";
                    return RedirectToAction("Addresses");
                }

                db.ShipAddresses.Remove(address);
                db.SaveChanges();

                TempData["Success"] = "Xóa địa chỉ thành công!";
                return RedirectToAction("Addresses");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return RedirectToAction("Addresses");
            }
        }

        // POST: User/AddAddress
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAddress(string ReceiverName, string ReceiverPhone, string ShipAddress1)
        {
            try
            {
                if (!IsLoggedIn())
                {
                    return RedirectToAction("Login", "Account");
                }

                // Validation
                if (string.IsNullOrWhiteSpace(ReceiverName))
                {
                    TempData["Error"] = "Tên người nhận không được để trống!";
                    return View();
                }

                if (string.IsNullOrWhiteSpace(ReceiverPhone))
                {
                    TempData["Error"] = "Số điện thoại không được để trống!";
                    return View();
                }

                if (string.IsNullOrWhiteSpace(ShipAddress1))
                {
                    TempData["Error"] = "Địa chỉ không được để trống!";
                    return View();
                }

                int userId = GetCurrentUserId();

                var address = new ShipAddress
                {
                    UserID = userId,
                    FullName = ReceiverName.Trim(),
                    Phone = ReceiverPhone.Trim(),
                    AddressLine = ShipAddress1.Trim()
                };

                db.ShipAddresses.Add(address);
                db.SaveChanges();

                TempData["Success"] = "Thêm địa chỉ thành công!";
                return RedirectToAction("Addresses");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return View();
            }
        }



        // GET: User/AddAddressUser
        public ActionResult AddAddressUser()
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            return View();
        }

        // POST: User/AddAddressUser
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAddressUser(ShipAddress model)
        {
            if (!IsLoggedIn())
            {
                return RedirectToAction("Login", "Account");
            }

            try
            {
                // Remove validation cho navigation properties
                ModelState.Remove("User");
                ModelState.Remove("Orders");

                // Validation
                if (string.IsNullOrWhiteSpace(model.FullName))
                {
                    TempData["Error"] = "Họ tên không được để trống!";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(model.Phone))
                {
                    TempData["Error"] = "Số điện thoại không được để trống!";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(model.City))
                {
                    TempData["Error"] = "Vui lòng chọn Tỉnh/Thành phố!";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(model.District))
                {
                    TempData["Error"] = "Vui lòng chọn Quận/Huyện!";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(model.Ward))
                {
                    TempData["Error"] = "Vui lòng chọn Phường/Xã!";
                    return View(model);
                }

                if (string.IsNullOrWhiteSpace(model.AddressLine))
                {
                    TempData["Error"] = "Địa chỉ cụ thể không được để trống!";
                    return View(model);
                }

                int userId = GetCurrentUserId();

                // Create new address
                var address = new ShipAddress
                {
                    UserID = userId,
                    FullName = model.FullName.Trim(),
                    Phone = model.Phone.Trim(),
                    City = model.City.Trim(),
                    District = model.District.Trim(),
                    Ward = model.Ward.Trim(),
                    AddressLine = model.AddressLine.Trim(),
                    Note = model.Note?.Trim()
                };

                db.ShipAddresses.Add(address);
                db.SaveChanges();

                TempData["Success"] = "Thêm địa chỉ thành công!";
                return RedirectToAction("Addresses");
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Có lỗi xảy ra: " + ex.Message;
                return View(model);
            }
        }

    }
}
