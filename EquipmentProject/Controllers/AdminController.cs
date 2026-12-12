using EquipmentProject.Data;
using EquipmentProject.Models;
using EquipmentProject.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

namespace EquipmentProject.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminController(
            ApplicationDbContext context,
            IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }
        public IActionResult SiteSettings()
        {
            if (!_context.SiteSettings.Any())
            {
                var siteconf = new SiteSettings
                {
                    ShopName = "Магазин",
                    ShopDesc = "",
                    HeaderInfo = "",
                    SubHeaderInfo = "",
                    SocialFacebook = "",
                    SocialInstagram = "",
                    SocialTelegram = "",
                    SocialYouTube = "",
                    SocialTikTok = "",
                    SocialWhatsApp = "",
                    SocialViber = "",
                    Contacts = new List<Contact>(),
                    WhyWes = new List<WhyWe>()
                };

                _context.Add(siteconf);
                _context.SaveChanges();


                return RedirectToAction("SiteSettings");
            }var siteSettings = _context.SiteSettings.Include(site=>site.Contacts).Include(site=>site.WhyWes).Include(site => site.Images)
    .OrderByDescending(s => s.Id)
    .First();

            var model = new SiteSettingViewModel
            {
                Id = siteSettings.Id,
                ShopName = siteSettings.ShopName,
                ShopDesc = siteSettings.ShopDesc,
                HeaderInfo = siteSettings.HeaderInfo,
                SubHeaderInfo = siteSettings.SubHeaderInfo,
                SocialFacebook = siteSettings.SocialFacebook,
                SocialInstagram = siteSettings.SocialInstagram,
                SocialTelegram = siteSettings.SocialTelegram,
                SocialTikTok = siteSettings.SocialTikTok,
                SocialWhatsApp = siteSettings.SocialWhatsApp,
                SocialYouTube = siteSettings.SocialYouTube,
                SocialViber = siteSettings.SocialViber,
                ImgForHeader = siteSettings.ImgPathForHeader,
                ImgForLogo = siteSettings.ImgPathForLogo,
                Images = siteSettings.Images.Where(i => !i.IsDeleted).ToList(),
                Contacts = siteSettings.Contacts,
                WhyWes = siteSettings.WhyWes
            };

            return View(model);
        }

        public async Task<IActionResult> ColorSettings()
        {
            if (_context.ColorSettings.Any())
            {
                var cs = await _context.ColorSettings
                    .OrderByDescending(x => x.Id)
                    .FirstOrDefaultAsync();

                var model = new ColorSettingViewModel
                {
                    CMain = cs?.CMain,
                    CNavbar = cs?.CNavbar,
                    CFooter = cs?.CFooter,
                    CMainButton = cs?.CMainButton,
                    CSecondButton = cs?.CSecondButton,

                    CPageCategory = cs?.CPageCategory,
                    CPageNProduct = cs?.CPageNProduct,
                    CPageFYProduct = cs?.CPageFYProduct,
                    CPageProduct = cs?.CPageProduct,

                    CText = cs?.CText
                };

                return View(model);
            }
            return View(new ColorSettingViewModel { });
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetSettings(SiteSettingViewModel siteSettings)
        {
            var siteconf = await _context.SiteSettings
                .Include(x => x.Contacts)
                .Include(x => x.WhyWes)
                .FirstOrDefaultAsync();

            if (siteconf == null)
            {
                siteconf = new SiteSettings();

                _context.SiteSettings.Add(siteconf);
            }

            siteconf.ShopName = siteSettings.ShopName;
            siteconf.ShopDesc = siteSettings.ShopDesc;
            siteconf.HeaderInfo = siteSettings.HeaderInfo;
            siteconf.SubHeaderInfo = siteSettings.SubHeaderInfo;

            siteconf.SocialTikTok = siteSettings.SocialTikTok;
            siteconf.SocialWhatsApp = siteSettings.SocialWhatsApp;
            siteconf.SocialYouTube = siteSettings.SocialYouTube;

            siteconf.SocialFacebook = siteSettings.SocialFacebook;
            siteconf.SocialInstagram = siteSettings.SocialInstagram;
            siteconf.SocialTelegram = siteSettings.SocialTelegram;
            siteconf.SocialViber = siteSettings.SocialViber;

            siteconf.ImgPathForLogo= await SaveImageAsync(
                siteSettings.MainImageForLogo,
                siteconf.ImgPathForLogo,
                "logo"
            );

            // Фото заголовка
            /*siteconf.ImgPathForHeader = await SaveImageAsync(
                siteSettings.Images,
                siteconf.ImgPathForHeader,
                "header"
            );*/
            foreach (var image in siteSettings.ImagesIFormFile)
            {
                var imagePath = await SaveImageAsync(
                    image,
                   null,
                    "header"
                );
                var imageI = new Images()
                {
                    ImgPath = imagePath
                };

                siteconf.Images.Add(imageI);
            }

            siteconf.Contacts = siteSettings.Contacts;

            if (siteSettings.WhyWes != null)
            {
                var uploadsFolder = Path.Combine(
                    Directory.GetCurrentDirectory(),
                    "wwwroot",
                    "uploads",
                    "whywes"
                );

                Directory.CreateDirectory(uploadsFolder);

                foreach (var whyWe in siteSettings.WhyWes)
                {
                    if (whyWe.MainImage != null &&
                        whyWe.MainImage.Length > 0)
                    {
                        var fileName =
                            Guid.NewGuid().ToString() +
                            Path.GetExtension(
                                whyWe.MainImage.FileName
                            );

                        var filePath = Path.Combine(
                            uploadsFolder,
                            fileName
                        );

                        using (var stream = new FileStream(
                            filePath,
                            FileMode.Create))
                        {
                            await whyWe.MainImage.CopyToAsync(stream);
                        }

                        whyWe.ImgPath =
                            "/uploads/whywes/" + fileName;
                    }
                }

                siteconf.WhyWes = siteSettings.WhyWes;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(SiteSettings));
        }

        [HttpGet]
        public IActionResult DeleteContacts(int id)
        {
            var ctd = _context.Contacts.Find(id);
            ctd.isdeleted = true;
            _context.SaveChanges();
            return RedirectToAction("SiteSettings");
        }

        public IActionResult DeleteWW(int id)
        {
            var wyWe = _context.WhyWe.Find(id);
            wyWe.isDeleted = true;
            _context.SaveChanges();
            return RedirectToAction("SiteSettings");

        }

        private async Task<string?> SaveImageAsync(
            IFormFile? file,
            string? oldPath,
            string folder)
        {
            if (file == null || file.Length == 0)
                return oldPath;

            var uploadsFolder = Path.Combine(
                Directory.GetCurrentDirectory(),
                "wwwroot",
                "uploads",
                folder
            );

            Directory.CreateDirectory(uploadsFolder);

            var fileName = Guid.NewGuid().ToString()
                + Path.GetExtension(file.FileName);

            var filePath = Path.Combine(uploadsFolder, fileName);

            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }

            return $"/uploads/{folder}/{fileName}";
        }

        public async Task<IActionResult> DeletedData()
        {
            var model = new DeletedDataViewModel
            {
                Categories = await _context.Categories
                    .Where(x => x.IsDeleted)
                    .ToListAsync(),

                Subcategories = await _context.Subcategories
                    .Where(x => x.IsDeleted)
                    .ToListAsync(),

                Products = await _context.Products
                    .Where(x => x.IsDeleted)
                    .ToListAsync()
            };

            return View(model);
    
        
        
        }



        public IActionResult DeleteImage(int id)
        {
            var image = _context.Images.Where(i => i.Id == id).FirstOrDefault();
            image.IsDeleted = true;
            _context.SaveChanges();
            DeleteImage(image.ImgPath);
            return RedirectToAction("SiteSettings");
        }

        private void DeleteImage(string? imagePath)
        {
            if (string.IsNullOrEmpty(imagePath))
                return;

            string fileName = Path.GetFileName(imagePath);

            string filePath = Path.Combine(
                _environment.WebRootPath,
                "uploads",
                "header",
                fileName
            );

            if (System.IO.File.Exists(filePath))
            {
                System.IO.File.Delete(filePath);
            }
        }


        public IActionResult SaveColorSettings(ColorSettingViewModel cs)
        {
            if (!_context.ColorSettings.Any())
            {
                var cls = new ColorSettings
                {
                    CMain = cs?.CMain,
                    CNavbar = cs?.CNavbar,
                    CFooter = cs?.CFooter,
                    CMainButton = cs?.CMainButton,
                    CSecondButton = cs?.CSecondButton,

                    CPageCategory = cs?.CPageCategory,
                    CPageNProduct = cs?.CPageNProduct,
                    CPageFYProduct = cs?.CPageFYProduct,
                    CPageProduct = cs?.CPageProduct,

                    CText = cs?.CText
                };

                _context.ColorSettings.Add(cls);
                _context.SaveChanges();

            }else
            {
                var lastcls = _context.ColorSettings.OrderBy(x => x.Id).Last();
                lastcls.CMain = cs?.CMain;
                lastcls.CNavbar = cs?.CNavbar;
                lastcls.CFooter = cs?.CFooter;
                lastcls.CMainButton = cs?.CMainButton;
                lastcls.CSecondButton = cs?.CSecondButton;

                lastcls.CPageCategory = cs?.CPageCategory;
                lastcls.CPageNProduct = cs?.CPageNProduct;
                lastcls.CPageFYProduct = cs?.CPageFYProduct;
                lastcls.CPageProduct = cs?.CPageProduct;

                lastcls.CText = cs?.CText;
                _context.SaveChanges();
            }
            return RedirectToAction("ColorSettings");
        }
    }

}
