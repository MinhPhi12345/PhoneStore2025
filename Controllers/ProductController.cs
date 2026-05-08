using PhoneStore2025.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Validation;
using System.IO;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class ProductController : Controller
    {
        PhoneStore2025Entities db = new PhoneStore2025Entities();

        // ==================== HELPER METHOD ====================
        private IEnumerable<Product> GetProductsByCategory(int categoryId, int? brandId = null)
        {
            var query = db.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => p.CateID == categoryId);

            if (brandId.HasValue)
            {
                query = query.Where(p => p.BrandID == brandId.Value);
            }

            return query
                .OrderByDescending(p => p.Created_At)
                .ToList();
        }

        // ==================== CRUD ACTIONS (GIỮ NGUYÊN) ====================
        public ActionResult Index()
        {
            var products = db.Products.ToList();
            return View(products);
        }

        public ActionResult Create()
        {
            ViewBag.Categories = new SelectList(db.Categories, "Id", "NameCate");
            ViewBag.Brands = new SelectList(db.Brands, "Id", "NameBra");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product product, HttpPostedFileBase ThumbnailImage, IEnumerable<HttpPostedFileBase> DetailImages)
        {
            if (ModelState.IsValid)
            {
                if (ThumbnailImage != null && ThumbnailImage.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ThumbnailImage.FileName);
                    string folder = Server.MapPath("~/Contents/images/Products/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fullPath = Path.Combine(folder, fileName);
                    ThumbnailImage.SaveAs(fullPath);

                    product.Thumbnail = "/Contents/images/Products/" + fileName;
                }

                db.Products.Add(product);
                db.SaveChanges();

                if (DetailImages != null)
                {
                    string detailFolder = Server.MapPath("~/Contents/images/ProductDetails/");
                    if (!Directory.Exists(detailFolder)) Directory.CreateDirectory(detailFolder);

                    foreach (var file in DetailImages.Where(f => f != null && f.ContentLength > 0))
                    {
                        string fileName = Guid.NewGuid() + "_" + Path.GetFileName(file.FileName);
                        string fullPath = Path.Combine(detailFolder, fileName);
                        file.SaveAs(fullPath);

                        db.ProductImages.Add(new ProductImage
                        {
                            ProID = product.Id,
                            Image_Url = "/Contents/images/ProductDetails/" + fileName
                        });
                    }
                }

                db.SaveChanges();
                TempData["Success"] = "Thêm sản phẩm thành công!";
                return RedirectToAction("Index");
            }

            ViewBag.Categories = new SelectList(db.Categories, "Id", "NameCate", product.CateID);
            ViewBag.Brands = new SelectList(db.Brands, "Id", "NameBra", product.BrandID);
            return View(product);
        }

        public ActionResult Details(int id)
        {
            var product = db.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.ProductImages)
                .FirstOrDefault(p => p.Id == id);

            if (product == null) return HttpNotFound();

            // Lấy All reviews (bao gồm cả reply) để hiển thị
            var reviews = db.Reviews
                .Include(r => r.User)
                .Where(r => r.ProID == id)
                .OrderByDescending(r => r.Created_At)
                .ToList();

            // Chỉ lấy REVIEWS GỐC (không phải reply) để tính trung bình
            var rootReviews = reviews.Where(r => r.ParentID == null).ToList();

            ViewBag.Reviews = reviews; // Hiển thị tất cả (bao gồm reply)
            ViewBag.ReviewCount = rootReviews.Count; // Đếm số đánh giá gốc
            ViewBag.AverageRating = rootReviews.Any()
                ? Math.Round((double)rootReviews.Average(r => r.Rating ?? 0), 1) // Chỉ tính reviews gốc có Rating
                : 0.0;

            // Kiểm tra quyền đánh giá
            if (Session["UserID"] != null)
            {
                int userId = (int)Session["UserID"];

                // Kiểm tra đã mua hàng
                bool hasPurchased = db.OrderDetails
                    .Any(od => od.ProID == id &&
                               od.Order.Status == "Completed" &&
                               od.Order.UserID == userId);

                // Kiểm tra đã đánh giá
                bool hasReviewed = db.Reviews
                    .Any(r => r.UserID == userId &&
                              r.ProID == id &&
                              r.ParentID == null);

                ViewBag.HasPurchased = hasPurchased;
                ViewBag.HasReviewed = hasReviewed;
                ViewBag.CanReview = hasPurchased && !hasReviewed;
            }
            else
            {
                ViewBag.HasPurchased = false;
                ViewBag.HasReviewed = false;
                ViewBag.CanReview = false;
            }

            // ===== SẢN PHẨM TƯƠNG TỰ - LẤY TỐI ĐA 50 SẢN PHẨM =====
            var related = new List<Product>();

            // Bước 1: Lấy sản phẩm cùng hãng (tối đa 30)
            if (product.BrandID.HasValue)
            {
                related = db.Products
                    .Include(p => p.Brand)
                    .Where(p => p.Id != id && p.BrandID == product.BrandID.Value)
                    .OrderBy(p => Guid.NewGuid())
                    .Take(30)
                    .ToList();
            }

            // Bước 2: Nếu chưa đủ 50, lấy thêm cùng danh mục
            if (related.Count < 50 && product.CateID.HasValue)
            {
                var excludeIds = related.Select(p => p.Id).ToList();
                var more = db.Products
                    .Include(p => p.Brand)
                    .Where(p => p.Id != id &&
                                p.CateID == product.CateID.Value &&
                                !excludeIds.Contains(p.Id))
                    .OrderBy(p => Guid.NewGuid())
                    .Take(50 - related.Count)
                    .ToList();
                related.AddRange(more);
            }

            // Bước 3: Nếu vẫn chưa đủ 50, lấy random các sản phẩm khác
            if (related.Count < 50)
            {
                var excludeIds = related.Select(p => p.Id).ToList();
                excludeIds.Add(id); // Loại bỏ sản phẩm hiện tại

                var more = db.Products
                    .Include(p => p.Brand)
                    .Where(p => !excludeIds.Contains(p.Id))
                    .OrderBy(p => Guid.NewGuid())
                    .Take(50 - related.Count)
                    .ToList();
                related.AddRange(more);
            }

            ViewBag.RelatedProducts = related;

            return View(product);
        }


        public ActionResult Edit(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);
            var product = db.Products.Find(id);
            if (product == null) return HttpNotFound();

            ViewBag.Categories = new SelectList(db.Categories, "Id", "NameCate", product.CateID);
            ViewBag.Brands = new SelectList(db.Brands, "Id", "NameBra", product.BrandID);
            return View(product);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Product product, HttpPostedFileBase ThumbnailImage, IEnumerable<HttpPostedFileBase> DetailImages)
        {
            if (ModelState.IsValid)
            {
                var existing = db.Products.Include(p => p.ProductImages)
                                         .FirstOrDefault(p => p.Id == product.Id);
                if (existing == null) return HttpNotFound();

                try
                {
                    if (ThumbnailImage != null && ThumbnailImage.ContentLength > 0)
                    {
                        if (!string.IsNullOrEmpty(existing.Thumbnail))
                        {
                            string oldPath = Server.MapPath(existing.Thumbnail);
                            if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                        }

                        string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ThumbnailImage.FileName);
                        string folder = Server.MapPath("~/Contents/images/Products/");
                        if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);
                        string fullPath = Path.Combine(folder, fileName);
                        ThumbnailImage.SaveAs(fullPath);

                        product.Thumbnail = "/Contents/images/Products/" + fileName;
                    }
                    else
                    {
                        product.Thumbnail = existing.Thumbnail;
                    }

                    var newDetailFiles = DetailImages?.Where(f => f != null && f.ContentLength > 0).ToList();
                    if (newDetailFiles != null && newDetailFiles.Any())
                    {
                        if (existing.ProductImages != null)
                        {
                            foreach (var img in existing.ProductImages.ToList())
                            {
                                if (!string.IsNullOrEmpty(img.Image_Url))
                                {
                                    string oldPath = Server.MapPath(img.Image_Url);
                                    if (System.IO.File.Exists(oldPath)) System.IO.File.Delete(oldPath);
                                }
                                db.ProductImages.Remove(img);
                            }
                        }

                        string detailFolder = Server.MapPath("~/Contents/images/ProductDetails/");
                        if (!Directory.Exists(detailFolder)) Directory.CreateDirectory(detailFolder);

                        foreach (var file in newDetailFiles)
                        {
                            string fileName = Guid.NewGuid() + "_" + Path.GetFileName(file.FileName);
                            string fullPath = Path.Combine(detailFolder, fileName);
                            file.SaveAs(fullPath);

                            db.ProductImages.Add(new ProductImage
                            {
                                ProID = product.Id,
                                Image_Url = "/Contents/images/ProductDetails/" + fileName
                            });
                        }
                    }

                    db.Entry(existing).CurrentValues.SetValues(product);
                    db.SaveChanges();

                    TempData["Success"] = "Cập nhật sản phẩm thành công!";
                    return RedirectToAction("Index");
                }
                catch (Exception ex)
                {
                    ModelState.AddModelError("", "Lỗi khi cập nhật: " + ex.Message);
                }
            }

            ViewBag.Categories = new SelectList(db.Categories, "Id", "NameCate", product.CateID);
            ViewBag.Brands = new SelectList(db.Brands, "Id", "NameBra", product.BrandID);
            return View(product);
        }

        public ActionResult Delete(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(System.Net.HttpStatusCode.BadRequest);

            var product = db.Products
                .Include(p => p.ProductImages)
                .Include(p => p.Reviews)
                .Include(p => p.CartItems)
                .Include(p => p.OrderDetails)
                .Include(p => p.ProductPromotions)
                .FirstOrDefault(p => p.Id == id);

            if (product == null) return HttpNotFound();
            return View(product);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            var product = db.Products
                .Include(p => p.ProductImages)
                .Include(p => p.Reviews)
                .Include(p => p.CartItems)
                .Include(p => p.OrderDetails)
                .Include(p => p.ProductPromotions)
                .FirstOrDefault(p => p.Id == id);

            if (product == null)
            {
                TempData["Error"] = "Sản phẩm không tồn tại!";
                return RedirectToAction("Index");
            }

            try
            {
                if (!string.IsNullOrEmpty(product.Thumbnail))
                {
                    var thumbPath = Server.MapPath(product.Thumbnail);
                    if (System.IO.File.Exists(thumbPath)) System.IO.File.Delete(thumbPath);
                }

                if (product.ProductImages != null)
                {
                    foreach (var img in product.ProductImages.ToList())
                    {
                        if (!string.IsNullOrEmpty(img.Image_Url))
                        {
                            var path = Server.MapPath(img.Image_Url);
                            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
                        }
                        db.ProductImages.Remove(img);
                    }
                }

                if (product.Reviews != null) db.Reviews.RemoveRange(product.Reviews);
                if (product.CartItems != null) db.CartItems.RemoveRange(product.CartItems);
                if (product.OrderDetails != null) db.OrderDetails.RemoveRange(product.OrderDetails);
                if (product.ProductPromotions != null) db.ProductPromotions.RemoveRange(product.ProductPromotions);

                db.Products.Remove(product);
                db.SaveChanges();

                TempData["Success"] = $"Đã xóa thành công sản phẩm \"{product.Name}\"!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Không thể xóa (có thể còn đơn hàng chưa hoàn tất). Chi tiết: " + ex.Message;
            }

            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult AddReview(int ProID, int Rating, string Comment = null)
        {
            if (Session["UserID"] == null)
            {
                TempData["Error"] = "Vui lòng đăng nhập để đánh giá!";
                return RedirectToAction("Details", new { id = ProID });
            }

            int userId = (int)Session["UserID"];

            bool daMua = db.OrderDetails.Any(od => od.ProID == ProID &&
                       od.Order.Status == "Completed" && od.Order.UserID == userId);

            bool daDanhGia = db.Reviews.Any(r => r.UserID == userId && r.ProID == ProID);

            if (!daMua || daDanhGia)
            {
                TempData["Error"] = daMua ? "Bạn đã đánh giá sản phẩm này rồi!" : "Bạn chỉ được đánh giá sản phẩm đã mua!";
                return RedirectToAction("Details", new { id = ProID });
            }

            var review = new Review
            {
                UserID = userId,
                ProID = ProID,
                Rating = Rating,
                Comment = string.IsNullOrWhiteSpace(Comment) ? null : Comment.Trim(),
                Created_At = DateTime.Now
            };

            db.Reviews.Add(review);
            db.SaveChanges();

            TempData["Success"] = "Cảm ơn bạn! Đánh giá đã được gửi thành công";
            return RedirectToAction("Details", new { id = ProID });
        }


        // ✅ ĐIỆN THOẠI
        public ActionResult Phone(int? brandId = null)
        {
            const int phoneCategoryId = 34;

            ViewBag.Brands = db.Brands.OrderBy(b => b.NameBra).ToList();
            ViewBag.SelectedBrandId = brandId;
            ViewBag.CategoryName = "Điện thoại";
            ViewBag.CategoryId = phoneCategoryId;

            // Lọc theo CateID + BrandID (nếu có)
            var products = GetProductsByCategory(phoneCategoryId, brandId);

            return View(products);
        }

        // ✅ LAPTOP
        public ActionResult Laptop(int? brandId = null)
        {
            const int laptopCategoryId = 35;

            ViewBag.Brands = db.Brands.OrderBy(b => b.NameBra).ToList();
            ViewBag.SelectedBrandId = brandId;
            ViewBag.CategoryName = "Laptop";
            ViewBag.CategoryId = laptopCategoryId;

            // Lọc theo CateID + BrandID (nếu có)
            var products = GetProductsByCategory(laptopCategoryId, brandId);

            return View("Phone", products); // ← Model chỉ chứa sản phẩm đã lọc
        }

        // ✅ PHỤ KIỆN
        public ActionResult PhuKien(int? brandId = null)
        {
            const int phuKienCategoryId = 31;

            ViewBag.Brands = db.Brands.OrderBy(b => b.NameBra).ToList();
            ViewBag.SelectedBrandId = brandId;
            ViewBag.CategoryName = "Phụ Kiện";
            ViewBag.CategoryId = phuKienCategoryId;

            // Lọc theo CateID + BrandID (nếu có)
            var products = GetProductsByCategory(phuKienCategoryId, brandId);

            return View("Phone", products);
        }

        // ✅ TẤT CẢ SẢN PHẨM
        public ActionResult AllProduct(int? brandId = null)
        {
            ViewBag.Brands = db.Brands.OrderBy(b => b.NameBra).ToList();
            ViewBag.SelectedBrandId = brandId;
            ViewBag.CategoryName = "Tất cả sản phẩm";
            ViewBag.CategoryId = null;

            var query = db.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .AsQueryable();

            if (brandId.HasValue)
            {
                query = query.Where(p => p.BrandID == brandId.Value);
            }

            var products = query
                .OrderByDescending(p => p.Created_At)
                .ToList();

            return View("Phone", products);
        }

        // ✅ TÌM KIẾM
        public ActionResult Search(string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword))
            {
                return RedirectToAction("About", "Home");
            }

            var results = db.Products
                            .Include(p => p.Brand)
                            .Where(p => p.Name.Contains(keyword))
                            .OrderByDescending(p => p.Created_At)
                            .ToList();

            ViewBag.Keyword = keyword;

            return View(results);
        }

        // PartialView
        public ActionResult _ProductList(int? brandId = null, int? categoryId = null)
        {
            int cateId = categoryId ?? 30;
            var products = GetProductsByCategory(cateId, brandId);
            return PartialView(products);
        }

        private void LoadReviewStats()
        {
            if (HttpContext.Application["GlobalReviewStats"] != null)
            {
                ViewBag.ReviewStats = HttpContext.Application["GlobalReviewStats"];
                return;
            }

            using (var db = new PhoneStore2025Entities())
            {
                var stats = db.Reviews
                    .Where(r => r.ProID.HasValue && r.ParentID == null && r.Rating.HasValue)
                    .GroupBy(r => r.ProID.Value)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        AvgRating = Math.Round(g.Average(r => r.Rating.Value), 1),
                        ReviewCount = g.Count()
                    })
                    .ToList();

                var dict = new Dictionary<int, object>();
                var allProductIds = db.Products.Select(p => p.Id).ToList();
                foreach (var id in allProductIds)
                {
                    dict[id] = new { AvgRating = 0.0, ReviewCount = 0 };
                }
                foreach (var s in stats)
                {
                    dict[s.ProductId] = new { AvgRating = s.AvgRating, ReviewCount = s.ReviewCount };
                }

                HttpContext.Application["GlobalReviewStats"] = dict;
                ViewBag.ReviewStats = dict;
            }
        }
    }
}
