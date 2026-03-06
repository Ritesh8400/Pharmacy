namespace Pharmacy.Models
{
    public class Medicine
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Brand { get; set; }
        public string Salt { get; set; }
        public string Strength { get; set; }
        public string PackSize { get; set; }
        public decimal PricePerTablet { get; set; }
        public decimal PricePerStrip { get; set; }
        public bool PrescriptionRequired { get; set; }
        public bool InStock { get; set; }
        public string Image { get; set; }
        public string Description { get; set; }
    }
}
