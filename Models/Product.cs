namespace ProductScraper.Models;

public class Product
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = string.Empty;
    public string Price { get; set; } = string.Empty;
    public string Brand { get; set; } = "Charlotte Tilbury";
    public string Url { get; set; } = string.Empty;
    public double? Rating { get; set; }
    public int? ReviewCount { get; set; }
    public string? Sku { get; set; }
    public string? ProductType { get; set; }
    public List<string> Ingredients { get; set; } = new List<string>();
    public Dictionary<string, string> AdditionalInfo { get; set; } = new Dictionary<string, string>();
}
