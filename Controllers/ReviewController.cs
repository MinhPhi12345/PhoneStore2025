using PhoneStore2025.Models;
using System;
using System.Data.Entity;
using System.Linq;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class ReviewController : Controller
    {
        PhoneStore2025Entities db = new PhoneStore2025Entities();

        // GET: AdminReview
        public ActionResult Index(string search = "", int rating = 0, int page = 1, int pageSize = 10)
        {
            // Kiểm tra admin
            if (Session["RoleUser"]?.ToString() != "Admin")
            {
                return RedirectToAction("Login", "Account");
            }

            var query = db.Reviews
                .Include(r => r.User)
                .Include(r => r.Product)
                .Where(r => r.ParentID == null); // Chỉ lấy đánh giá gốc (không phải reply)

            // Tìm kiếm
            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(r =>
                    r.User.FullName.Contains(search) ||
                    r.Product.Name.Contains(search) ||
                    r.Comment.Contains(search)
                );
            }

            // Filter theo rating
            if (rating > 0)
            {
                query = query.Where(r => r.Rating == rating);
            }

            // Tổng số đánh giá
            ViewBag.TotalReviews = query.Count();

            // Statistics
            ViewBag.TotalRating5 = db.Reviews.Count(r => r.Rating == 5 && r.ParentID == null);
            ViewBag.TotalRating4 = db.Reviews.Count(r => r.Rating == 4 && r.ParentID == null);
            ViewBag.TotalRating3 = db.Reviews.Count(r => r.Rating == 3 && r.ParentID == null);
            ViewBag.TotalRating2 = db.Reviews.Count(r => r.Rating == 2 && r.ParentID == null);
            ViewBag.TotalRating1 = db.Reviews.Count(r => r.Rating == 1 && r.ParentID == null);

            var avgRating = db.Reviews.Where(r => r.ParentID == null).Average(r => (double?)r.Rating) ?? 0;
            ViewBag.AverageRating = Math.Round(avgRating, 1);

            // Phân trang
            var totalRecords = query.Count();
            ViewBag.TotalPages = (int)Math.Ceiling((double)totalRecords / pageSize);
            ViewBag.Page = page;
            ViewBag.Search = search;
            ViewBag.Rating = rating;

            var reviews = query
                .OrderByDescending(r => r.Created_At)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            return View(reviews);
        }

        // POST: AdminReview/Reply
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reply(int reviewId, string replyContent)
        {
            if (Session["RoleUser"]?.ToString() != "Admin")
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("Index");
            }

            if (string.IsNullOrWhiteSpace(replyContent))
            {
                TempData["Error"] = "Nội dung phản hồi không được để trống!";
                return RedirectToAction("Index");
            }

            var review = db.Reviews.Find(reviewId);
            if (review == null)
            {
                TempData["Error"] = "Không tìm thấy đánh giá!";
                return RedirectToAction("Index");
            }

            var adminId = Session["UserID"] != null ? (int)Session["UserID"] : (int?)null;

            var reply = new Review
            {
                UserID = adminId,
                ProID = review.ProID,
                Rating = null, // Reply không có rating
                Comment = replyContent,
                Created_At = DateTime.Now,
                ParentID = reviewId
            };

            db.Reviews.Add(reply);
            db.SaveChanges();

            TempData["Success"] = "Đã gửi phản hồi thành công!";
            return RedirectToAction("Index", new { page = Request.QueryString["page"] });
        }

        // GET: AdminReview/Delete
        public ActionResult Delete(int id)
        {
            if (Session["RoleUser"]?.ToString() != "Admin")
            {
                TempData["Error"] = "Bạn không có quyền thực hiện thao tác này!";
                return RedirectToAction("Index");
            }

            var review = db.Reviews.Find(id);
            if (review == null)
            {
                TempData["Error"] = "Không tìm thấy đánh giá!";
                return RedirectToAction("Index");
            }

            // Xóa các reply trước
            var replies = db.Reviews.Where(r => r.ParentID == id).ToList();
            db.Reviews.RemoveRange(replies);

            // Xóa đánh giá chính
            db.Reviews.Remove(review);
            db.SaveChanges();

            TempData["Success"] = "Đã xóa đánh giá và các phản hồi thành công!";
            return RedirectToAction("Index", new { page = Request.QueryString["page"] });
        }
    }
}
