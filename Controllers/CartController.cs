using PhoneStore2025.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Diagnostics;
using System.Linq;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class CartController : Controller
    {
        private PhoneStore2025Entities db = new PhoneStore2025Entities();

        // 1. Thêm vào giỏ hàng
        public ActionResult AddToCart(int id, int quantity = 1)
        {
            if (Session["UserID"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập!";
                return RedirectToAction("Login", "Account");
            }

            int userId = (int)Session["UserID"];
            var product = db.Products.FirstOrDefault(p => p.Id == id);
            if (product == null || product.Quantity <= 0)
            {
                TempData["Error"] = "Sản phẩm tạm hết hàng!";
                return RedirectToAction("Details", "Product", new { id = id });
            }

            int stock = product.Quantity ?? 0;
            var exist = db.CartItems.FirstOrDefault(c => c.UserID == userId && c.ProID == id);

            int currentInCart = exist?.Quantity ?? 0;
            int willAdd = quantity;
            int maxCanAdd = stock - currentInCart;

            if (maxCanAdd <= 0)
            {
                TempData["Error"] = $"Sản phẩm chỉ còn {stock} cái, bạn đã có đủ trong giỏ hàng!";
                return RedirectToAction("Details", "Product", new { id = id });
            }

            if (willAdd > maxCanAdd)
                willAdd = maxCanAdd;

            decimal price = product.Discount_Price.HasValue && product.Discount_Price > 0
                ? product.Discount_Price.Value : product.Price;

            if (exist != null)
            {
                exist.Quantity += willAdd;
            }
            else
            {
                db.CartItems.Add(new CartItem
                {
                    UserID = userId,
                    ProID = id,
                    Quantity = willAdd,
                    Created_At = DateTime.Now,
                    UnitPrice = price,
                    ProductName = product.Name
                });
            }

            db.SaveChanges();
            TempData["Success"] = willAdd > 1
                ? $"Đã thêm {willAdd} sản phẩm vào giỏ hàng!"
                : "Đã thêm vào giỏ hàng!";

            return RedirectToAction("Index", "Cart");
        }

        [HttpPost]
        public JsonResult AddToCartAjax(int id, int quantity = 1)
        {
            if (Session["UserID"] == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập để thêm vào giỏ hàng!" });

            int userId = (int)Session["UserID"];
            var product = db.Products.FirstOrDefault(p => p.Id == id);
            if (product == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại" });

            if (product.Quantity <= 0)
                return Json(new { success = false, message = "Sản phẩm tạm hết hàng!" });

            int stock = product.Quantity ?? 0;
            var exist = db.CartItems.FirstOrDefault(c => c.UserID == userId && c.ProID == id);
            int currentInCart = exist?.Quantity ?? 0;
            int maxCanAdd = stock - currentInCart;

            if (maxCanAdd <= 0)
                return Json(new { success = false, message = $"Chỉ còn {stock} sản phẩm trong kho!" });

            int willAdd = quantity > maxCanAdd ? maxCanAdd : quantity;

            decimal price = product.Discount_Price ?? product.Price;

            if (exist != null)
            {
                exist.Quantity += willAdd;
            }
            else
            {
                db.CartItems.Add(new CartItem
                {
                    UserID = userId,
                    ProID = id,
                    Quantity = willAdd,
                    Created_At = DateTime.Now,
                    UnitPrice = price,
                    ProductName = product.Name
                });
            }

            db.SaveChanges();

            int cartCount = db.CartItems.Where(c => c.UserID == userId).Sum(c => c.Quantity ?? 0);

            return Json(new
            {
                success = true,
                added = willAdd,
                cartCount = cartCount,
                message = willAdd == 1
                    ? "Đã thêm vào giỏ hàng!"
                    : $"Đã thêm {willAdd} sản phẩm vào giỏ hàng!"
            });
        }

        // 2. Xem giỏ hàng
        public ActionResult Index()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");
            int userId = (int)Session["UserID"];
            var cartItems = db.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserID == userId)
                .ToList();
            return View(cartItems);
        }

        // 3. Cập nhật số lượng
        [HttpPost]
        public JsonResult UpdateQuantity(int cartId, int quantity)
        {
            if (Session["UserID"] == null)
                return Json(new { success = false, message = "Vui lòng đăng nhập" });

            int userId = (int)Session["UserID"];
            var item = db.CartItems.Include(c => c.Product)
                        .FirstOrDefault(c => c.Id == cartId && c.UserID == userId);

            if (item == null)
                return Json(new { success = false, message = "Sản phẩm không tồn tại trong giỏ hàng" });

            int stock = item.Product.Quantity ?? 0;

            if (quantity > stock)
            {
                return Json(new
                {
                    success = false,
                    message = $"Chỉ còn {stock} sản phẩm trong kho!",
                    maxAvailable = stock
                });
            }

            if (quantity <= 0)
            {
                db.CartItems.Remove(item);
                db.SaveChanges();

                var cartItems = db.CartItems.Include(c => c.Product)
                                    .Where(c => c.UserID == userId).ToList();

                return Json(new
                {
                    success = true,
                    removed = true,
                    newTotal = cartItems.Sum(c => c.GetTotalPrice()).ToString("N0")
                });
            }

            item.Quantity = quantity;
            db.SaveChanges();

            var allCartItems = db.CartItems.Include(c => c.Product)
                                .Where(c => c.UserID == userId).ToList();

            decimal itemTotal = item.GetTotalPrice();

            return Json(new
            {
                success = true,
                removed = false,
                quantity = quantity,
                itemTotal = itemTotal.ToString("N0"),
                newTotal = allCartItems.Sum(c => c.GetTotalPrice()).ToString("N0")
            });
        }
        // 4. Xóa sản phẩm khỏi giỏ
        public ActionResult Remove(int id)
        {
            if (Session["UserID"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để thực hiện thao tác!";
                return RedirectToAction("Login", "Account");
            }

            int userId = (int)Session["UserID"];

            var item = db.CartItems
                         .Include("Product")
                         .FirstOrDefault(c => c.Id == id && c.UserID == userId);

            if (item == null)
            {
                TempData["Error"] = "Mục giỏ hàng không tồn tại hoặc bạn không có quyền truy cập.";
                return RedirectToAction("Index");
            }

            db.CartItems.Remove(item);
            db.SaveChanges();

            TempData["Success"] = $"Đã xóa sản phẩm {item.Product?.Name} khỏi giỏ hàng.";

            return RedirectToAction("Index");
        }

        // GET: Cart/Checkout
        public ActionResult Checkout()
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserID"];

            var cartList = db.CartItems
                .Where(c => c.UserID == userId)
                .Select(c => new
                {
                    c.ProID,
                    c.Quantity,
                    ProductName = c.Product.Name,
                    Thumbnail = c.Product.Thumbnail,
                    UnitPrice = c.Product.Price
                })
                .ToList();

            var dynamicCart = cartList.Select(x =>
            {
                dynamic item = new System.Dynamic.ExpandoObject();
                item.ProID = x.ProID;
                item.ProductName = x.ProductName;
                item.Thumbnail = x.Thumbnail;
                item.Quantity = x.Quantity.Value;

                var product = db.Products.FirstOrDefault(p => p.Id == x.ProID);
                decimal price = (product.Discount_Price.HasValue && product.Discount_Price > 0)
                    ? product.Discount_Price.Value
                    : product.Price;

                item.UnitPrice = price;
                item.TotalPrice = price * x.Quantity.Value;
                return item;
            }).ToList();

            ViewBag.CartItems = dynamicCart;
            ViewBag.SubTotal = dynamicCart.Sum(x => (decimal)x.TotalPrice);

            ViewBag.ShipAddresses = db.ShipAddresses
                .Where(a => a.UserID == userId)
                .ToList();

            ViewBag.PaymentMethods = db.PaymentMethods.ToList();

            ViewBag.Promotions = db.Promotions
                .Where(p => p.Active == true &&
                           p.StartDate <= DateTime.Today &&
                           p.EndDate >= DateTime.Today)
                .ToList();

            return View();
        }

        // POST: Cart/Checkout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Checkout(int AddressID, int PaymentID, string PromotionCode = null)
        {
            if (Session["UserID"] == null) return RedirectToAction("Login", "Account");
            int userId = (int)Session["UserID"];

            var cartItems = db.CartItems.Where(c => c.UserID == userId).ToList();
            if (!cartItems.Any())
            {
                TempData["Error"] = "Giỏ hàng trống!";
                return RedirectToAction("Checkout");
            }

            decimal subtotal = cartItems.Sum(c => c.UnitPrice.Value * c.Quantity.Value);
            decimal discountPercent = 0;
            Promotion promo = null;

            if (!string.IsNullOrWhiteSpace(PromotionCode))
            {
                promo = db.Promotions.FirstOrDefault(p =>
                    p.Code.Trim().ToUpper() == PromotionCode.Trim().ToUpper()
                    && p.Active == true && p.StartDate <= DateTime.Today && p.EndDate >= DateTime.Today);

                if (promo != null)
                    discountPercent = promo.Discount_Percent ?? 0;
                else
                {
                    TempData["Error"] = "Mã giảm giá không hợp lệ!";
                    return RedirectToAction("Checkout");
                }
            }

            decimal totalAmount = subtotal * (100 - discountPercent) / 100m;

            var order = new Order
            {
                UserID = userId,
                AddressID = AddressID,
                PromotionID = promo?.Id,
                PaymentID = PaymentID,
                Total_Amount = totalAmount,
                Status = "Pending",
                Created_At = DateTime.Now
            };

            db.Orders.Add(order);
            db.SaveChanges();

            foreach (var c in cartItems)
            {
                db.OrderDetails.Add(new OrderDetail
                {
                    OrderID = order.Id,
                    ProID = c.ProID,
                    Quantity = c.Quantity.Value,
                    Price = c.UnitPrice.Value,
                });
            }
            db.SaveChanges();

            if (PaymentID == 2)
            {
                Session["PendingOrderId"] = order.Id;
                return RedirectToAction("QRPayFixed", new { orderId = order.Id });
            }

            db.CartItems.RemoveRange(cartItems);
            db.SaveChanges();
            TempData["Success"] = $"Đặt hàng thành công! Mã đơn: #{order.Id:0000}. Vui lòng chuẩn bị tiền mặt khi nhận hàng.";
            return RedirectToAction("OrderSuccess", new { id = order.Id });
        }

        // ORDER SUCCESS
        public ActionResult OrderSuccess(int id)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserID"];

            var order = db.Orders
                .Include("ShipAddress")
                .Include("PaymentMethod")
                .Include("Promotion")
                .Include("OrderDetails.Product")
                .Include("User")
                .FirstOrDefault(o => o.Id == id && o.UserID == userId);

            if (order == null) return HttpNotFound();
            return View(order);
        }

        // ADD ADDRESS
        public ActionResult AddAddress()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddAddress(ShipAddress model)
        {
            if (ModelState.IsValid)
            {
                if (Session["UserID"] != null)
                {
                    int userId = (int)Session["UserID"];
                    model.UserID = userId; // Quan trọng!

                    db.ShipAddresses.Add(model);
                    db.SaveChanges();

                    TempData["Success"] = "Địa chỉ mới đã được thêm thành công!";
                    return RedirectToAction("Checkout");
                }
                else
                {
                    TempData["Error"] = "Vui lòng đăng nhập để thêm địa chỉ.";
                    return RedirectToAction("Login", "Account");
                }
            }

            TempData["Error"] = "Vui lòng kiểm tra lại thông tin!";
            return View(model);
        }


        // APPLY PROMOTION
        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult ApplyPromotion(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                return Json(new { success = false, message = "Vui lòng nhập mã giảm giá." });
            }

            var promo = db.Promotions.FirstOrDefault(p =>
                p.Code.ToUpper() == code.Trim().ToUpper() &&
                p.Active == true &&
                p.StartDate <= DateTime.Now &&
                p.EndDate >= DateTime.Now
            );

            if (promo == null)
            {
                return Json(new { success = false, message = "Mã giảm giá không hợp lệ hoặc đã hết hạn." });
            }

            if (Session["UserID"] == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập để áp dụng mã giảm giá." });
            }

            int userId = Convert.ToInt32(Session["UserID"]);

            var cartItems = db.CartItems
                              .Where(c => c.UserID == userId)
                              .ToList();

            if (!cartItems.Any())
            {
                return Json(new { success = false, message = "Giỏ hàng trống." });
            }

            decimal subtotal = cartItems.Sum(c => (c.UnitPrice ?? 0m) * c.Quantity.GetValueOrDefault());

            decimal discountAmount = subtotal * (promo.Discount_Percent ?? 0) / 100m;
            decimal total = subtotal - discountAmount;

            return Json(new
            {
                success = true,
                message = $"Áp dụng thành công mã {promo.Code}, giảm {promo.Discount_Percent}%!",
                discount = discountAmount,
                total = total
            });
        }

        // QR PAY FIXED
        public ActionResult QRPayFixed(int orderId)
        {
            if (Session["UserID"] == null)
                return RedirectToAction("Login", "Account");

            int userId = (int)Session["UserID"];

            var order = db.Orders.FirstOrDefault(o => o.Id == orderId && o.UserID == userId);
            if (order == null) return HttpNotFound();

            ViewBag.OrderId = order.Id;
            ViewBag.TotalAmount = order.Total_Amount;
            return View();
        }

        // XÁC NHẬN THANH TOÁN QR
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult ConfirmQRPayment(int orderId)
        {
            if (Session["UserID"] == null)
            {
                return Json(new { success = false, message = "Vui lòng đăng nhập!" });
            }

            int userId = (int)Session["UserID"];

            try
            {
                var order = db.Orders.FirstOrDefault(o =>
                    o.Id == orderId &&
                    o.UserID == userId &&
                    o.Status == "Pending"
                );

                if (order == null)
                {
                    TempData["Error"] = "Đơn hàng không tồn tại hoặc đã được xử lý!";
                    return RedirectToAction("Index", "Cart");
                }

                var cartItems = db.CartItems.Where(c => c.UserID == userId).ToList();
                if (cartItems.Any())
                {
                    db.CartItems.RemoveRange(cartItems);
                }

                db.SaveChanges();
                Session.Remove("PendingOrderId");

                TempData["Success"] = $"Thanh toán QR thành công! Đơn hàng #{orderId:0000} đang chờ xử lý.";
                return RedirectToAction("OrderSuccess", new { id = orderId });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"QR Payment Error: {ex.Message}");

                TempData["Error"] = "Có lỗi xảy ra. Vui lòng thử lại!";
                return RedirectToAction("Checkout");
            }
        }
    }
}
