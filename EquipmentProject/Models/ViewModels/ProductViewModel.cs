using EquipmentProject.Enums;

namespace EquipmentProject.Models.ViewModels
{
    public class ProductViewModel
    {
       
        public string ProductName { get; set; }
        public int Id { get; set; }
        public int Articul { get; set; }
        public int Price { get; set; }  

        public int CategoryId { get; set; }
        public int SubcategoryId { get; set; }
        public string ShortDescription { get; set; }
        public string FullDescription { get; set; }
        public bool IsNew { get; set; }
        public bool IsRecomended { get; set; }
        public bool IsDeleted { get; set; }
        public string ImgPath { get; set; }
        public string SubCategoryName { get; set; }
        public string? YouTubeVideo { get; set; }
        public ProductStatus Status { get; set; } 

        public DateTime? AvailableDate { get; set; }

        public IFormFileCollection GalleryImages { get; set; }
        public List<Images> Images { get; set; } = new();

        public IFormFile MainImage { get; set; }

        public string View { get; set; }

        public List<TechnicalCharacteristic> TechnicalCharacteristics { get; set; } = new List<TechnicalCharacteristic>();

        public List<Product> products { get; set; } = new List<Product>();
        public List<Category> Categories { get; set; } = new List<Category>();
        public List<Product> Products { get; set; } = new List<Product>();
    }
}
