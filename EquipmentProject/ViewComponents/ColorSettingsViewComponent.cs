using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using EquipmentProject.Data;
using EquipmentProject.Models.ViewModels;

namespace EquipmentProject.ViewComponents
{
    public class ColorSettingsViewComponent : ViewComponent
    {
        private readonly ApplicationDbContext _context;

        public ColorSettingsViewComponent(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var cs = await _context.ColorSettings
                .OrderByDescending(x => x.Id)
                .FirstOrDefaultAsync();

            var model = new ColorSettingViewModel();

            if (cs != null)
            {
                model.CMain = cs.CMain;
                model.CNavbar = cs.CNavbar;
                model.CFooter = cs.CFooter;
                model.CMainButton = cs.CMainButton;
                model.CSecondButton = cs.CSecondButton;
                model.CPageCategory = cs.CPageCategory;
                model.CPageNProduct = cs.CPageNProduct;
                model.CPageFYProduct = cs.CPageFYProduct;
                model.CPageProduct = cs.CPageProduct;
                model.CText = cs.CText;
            }

            return View(model);
        }
    }
}