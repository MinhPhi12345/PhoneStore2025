using PhoneStore2025.Models;
using System;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.Mvc;

namespace PhoneStore2025.Controllers
{
    public class BannerController : Controller
    {
        private PhoneStore2025Entities db = new PhoneStore2025Entities();

        // Danh sách banner
        public ActionResult Index()
        {
            var banners = db.Banners.Include(b => b.Product).OrderByDescending(x => x.Created_At);
            return View(banners.ToList());
        }

        // Form thêm mới
        public ActionResult Create()
        {
            ViewBag.Product_Id = new SelectList(db.Products, "Id", "Name");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Banner banner, HttpPostedFileBase ImageDesktopFile, HttpPostedFileBase ImageMobileFile)
        {
            if (ModelState.IsValid)
            {
                // Upload ảnh Desktop
                if (ImageDesktopFile != null && ImageDesktopFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageDesktopFile.FileName);
                    string folder = Server.MapPath("~/Contents/images/Banners/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fullPath = Path.Combine(folder, fileName);
                    ImageDesktopFile.SaveAs(fullPath);
                    banner.Image_Desktop = "/Contents/images/Banners/" + fileName;
                }
                else
                {
                    //Nếu không upload ảnh Desktop, gán giá trị mặc định
                    banner.Image_Desktop = "/Contents/images/default-banner.jpg";
                }

                // Upload ảnh Mobile
                if (ImageMobileFile != null && ImageMobileFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageMobileFile.FileName);
                    string folder = Server.MapPath("~/Contents/images/Banners/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fullPath = Path.Combine(folder, fileName);
                    ImageMobileFile.SaveAs(fullPath);
                    banner.Image_Mobile = "/Contents/images/Banners/" + fileName;
                }
                else
                {
                    //Nếu không upload Mobile, dùng ảnh Desktop hoặc mặc định
                    banner.Image_Mobile = banner.Image_Desktop;
                }

                // Đảm bảo Position có giá trị
                if (string.IsNullOrWhiteSpace(banner.Position))
                {
                    banner.Position = "main"; // Hoặc giá trị mặc định khác
                }

                banner.Created_At = DateTime.Now;

                try
                {
                    db.Banners.Add(banner);
                    db.SaveChanges();
                    return RedirectToAction("Index");
                }
                catch (System.Data.Entity.Validation.DbEntityValidationException ex)
                {
                    foreach (var eve in ex.EntityValidationErrors)
                        foreach (var ve in eve.ValidationErrors)
                            ModelState.AddModelError(ve.PropertyName, ve.ErrorMessage);
                }
            }
            ViewBag.Product_Id = new SelectList(db.Products, "Id", "Name", banner.Product_Id);
            return View(banner);
        }


        // Form sửa
        public ActionResult Edit(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            Banner banner = db.Banners.Find(id);
            if (banner == null) return HttpNotFound();

            ViewBag.Product_Id = new SelectList(db.Products, "Id", "Name", banner.Product_Id);
            return View(banner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Banner banner, HttpPostedFileBase ImageDesktopFile, HttpPostedFileBase ImageMobileFile)
        {
            if (ModelState.IsValid)
            {
                var current = db.Banners.Find(banner.Id);
                if (current == null) return HttpNotFound();

                if (ImageDesktopFile != null && ImageDesktopFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageDesktopFile.FileName);
                    string folder = Server.MapPath("~/Contents/images/Banner/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fullPath = Path.Combine(folder, fileName);
                    ImageDesktopFile.SaveAs(fullPath);

                    current.Image_Desktop = "/Contents/images/Banner/" + fileName;
                }
                if (ImageMobileFile != null && ImageMobileFile.ContentLength > 0)
                {
                    string fileName = Guid.NewGuid() + "_" + Path.GetFileName(ImageMobileFile.FileName);
                    string folder = Server.MapPath("~/Contents/images/Banner/");
                    if (!Directory.Exists(folder)) Directory.CreateDirectory(folder);

                    string fullPath = Path.Combine(folder, fileName);
                    ImageMobileFile.SaveAs(fullPath);

                    current.Image_Mobile = "/Contents/images/Banner/" + fileName;
                }

                // Cập nhật các trường khác
                current.Title = banner.Title;
                current.Url = banner.Url;
                current.Position = banner.Position;
                current.Sort_Order = banner.Sort_Order;
                current.Is_Active = banner.Is_Active;
                current.Product_Id = banner.Product_Id;
                // Không sửa Created_At

                db.Entry(current).State = EntityState.Modified;
                db.SaveChanges();
                return RedirectToAction("Index");
            }
            ViewBag.Product_Id = new SelectList(db.Products, "Id", "Name", banner.Product_Id);
            return View(banner);
        }

        // Xóa
        public ActionResult Delete(int? id)
        {
            if (id == null) return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            Banner banner = db.Banners.Find(id);
            if (banner == null) return HttpNotFound();
            return View(banner);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Banner banner = db.Banners.Find(id);
            db.Banners.Remove(banner);
            db.SaveChanges();
            return RedirectToAction("Index");
        }
    }
}
