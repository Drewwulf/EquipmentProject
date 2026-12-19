using System.Globalization;

namespace EquipmentProject.Models
{
    public class ColorSettings
    {
        public int Id { get; set; }

        public string CMain { get; set; }
        public string CNavbar { get; set; }
        public string CFooter { get; set; }
        public string CMainButton { get; set; }
        public string CSecondButton { get; set; }

        public string CPageCategory { get; set; }
        public string CPageNProduct { get; set; }
        public string CPageFYProduct { get; set; }
        public string CPageProduct { get; set; }

        public string CText { get; set; }
    }
}
