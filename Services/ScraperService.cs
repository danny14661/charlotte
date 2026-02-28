using HtmlAgilityPack;
using ProductScraper.Models;

namespace ProductScraper.Services;

public class ScraperService
{
    private readonly HttpClient _httpClient;

    public ScraperService(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<Product> ScrapeProductAsync(string url)
    {
        // Validate URL is from charlottetilbury.com
        if (!IsValidDomain(url))
        {
            throw new ArgumentException("URL must be from charlottetilbury.com");
        }

        try
        {
            // Add User-Agent header to avoid being blocked
            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36");
            request.Headers.Add("Accept", "text/html,application/xhtml+xml,application/xml;q=0.9,image/webp,*/*;q=0.8");
            request.Headers.Add("Accept-Language", "en-US,en;q=0.5");

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();

            var html = await response.Content.ReadAsStringAsync();

            // Load HTML document
            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            // Extract OpenGraph and product meta tags
            var title = GetMetaTagContent(doc, "og:title");
            var description = GetMetaTagContent(doc, "og:description");
            var imageUrl = ExtractImageUrlWithFallbacks(doc);
            
            // Extract price with multiple fallback methods
            var (price, currency) = ExtractPriceWithFallbacks(doc);
            var formattedPrice = FormatPrice(price, currency);

            // Extract rating and review count from structured data
            var (rating, reviewCount) = ExtractRatingFromStructuredData(doc);
            
            // Extract SKU from data attributes
            var sku = ExtractProductSku(doc);
            
            // Extract product type/category
            var productType = ExtractProductType(doc);
            
            // Extract ingredients if available
            var ingredients = ExtractIngredients(doc);
            
            // Extract additional product information
            var additionalInfo = ExtractAdditionalInfo(doc);

            var product = new Product
            {
                Title = title ?? "Unknown",
                Description = description ?? string.Empty,
                ImageUrl = imageUrl ?? string.Empty,
                Price = formattedPrice,
                Brand = "Charlotte Tilbury",
                Url = url,
                Rating = rating,
                ReviewCount = reviewCount,
                Sku = sku,
                ProductType = productType,
                Ingredients = ingredients,
                AdditionalInfo = additionalInfo
            };

            return product;
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException($"Failed to fetch URL: {ex.Message}", ex);
        }
    }

    private bool IsValidDomain(string url)
    {
        try
        {
            var uri = new Uri(url);
            return uri.Host.Contains("charlottetilbury.com");
        }
        catch
        {
            return false;
        }
    }

    private string? ExtractImageUrlWithFallbacks(HtmlDocument doc)
    {
        string? imageUrl = null;

        try
        {
            // Try 1: OpenGraph image meta tag
            imageUrl = GetMetaTagContent(doc, "og:image");
            if (!string.IsNullOrWhiteSpace(imageUrl))
                return imageUrl;

            // Try 2: Twitter image meta tag
            imageUrl = GetMetaTagContent(doc, "twitter:image");
            if (!string.IsNullOrWhiteSpace(imageUrl))
                return imageUrl;

            // Try 3: Product image in JSON-LD
            var jsonLdNodes = doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']");
            if (jsonLdNodes != null)
            {
                foreach (var jsonLdNode in jsonLdNodes)
                {
                    var jsonContent = jsonLdNode.InnerText;
                    
                    // Try to extract image URL from productImage or image field
                    var imageMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"(?:image|productImage|url)\"\\s*:\\s*\"([^\"]+)\"");
                    if (imageMatch.Success)
                    {
                        imageUrl = imageMatch.Groups[1].Value;
                        if (!string.IsNullOrWhiteSpace(imageUrl))
                            return imageUrl;
                    }

                    // Try array format: "image": ["url1", "url2"]
                    var imageArrayMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"image\"\\s*:\\s*\\[\"([^\"]+)\"");
                    if (imageArrayMatch.Success)
                    {
                        imageUrl = imageArrayMatch.Groups[1].Value;
                        if (!string.IsNullOrWhiteSpace(imageUrl))
                            return imageUrl;
                    }
                }
            }

            // Try 4: Look for main product image in HTML
            var imageElement = doc.DocumentNode.SelectSingleNode(
                "//img[@class='product-image'] | //img[@class='main-image'] | //figure//img[@src] | //picture//img[@src]"
            );
            if (imageElement != null)
            {
                imageUrl = imageElement.GetAttributeValue("src", null);
                if (!string.IsNullOrWhiteSpace(imageUrl))
                {
                    // Make URL absolute if needed
                    imageUrl = MakeAbsoluteUrl(imageUrl);
                    return imageUrl;
                }
            }

            // Try 5: Look for data-src attribute (lazy loading)
            var lazyImage = doc.DocumentNode.SelectSingleNode("//img[@data-src]");
            if (lazyImage != null)
            {
                imageUrl = lazyImage.GetAttributeValue("data-src", null);
                if (!string.IsNullOrWhiteSpace(imageUrl))
                {
                    imageUrl = MakeAbsoluteUrl(imageUrl);
                    return imageUrl;
                }
            }

            // Try 6: Look for any img with src in product section
            var anyProductImage = doc.DocumentNode.SelectSingleNode("//main//img[@src] | //*[@class*='product']//img[@src]");
            if (anyProductImage != null)
            {
                imageUrl = anyProductImage.GetAttributeValue("src", null);
                if (!string.IsNullOrWhiteSpace(imageUrl))
                {
                    imageUrl = MakeAbsoluteUrl(imageUrl);
                    return imageUrl;
                }
            }
        }
        catch
        {
            // Continue to return null
        }

        return imageUrl;
    }

    private string MakeAbsoluteUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return url;

        if (url.StartsWith("http://") || url.StartsWith("https://"))
            return url;

        if (url.StartsWith("//"))
            return "https:" + url;

        if (url.StartsWith("/"))
            return "https://www.charlottetilbury.com" + url;

        return "https://www.charlottetilbury.com/" + url;
    }

    private string? GetMetaTagContent(HtmlDocument doc, string property)
    {
        var node = doc.DocumentNode.SelectSingleNode($"//meta[@property='{property}']");
        return node?.GetAttributeValue("content", null);
    }

    private string FormatPrice(string? amount, string? currency)
    {
        if (string.IsNullOrWhiteSpace(amount))
            return "N/A";

        var currencySymbol = currency switch
        {
            "GBP" => "£",
            "USD" => "$",
            "EUR" => "€",
            _ => currency ?? ""
        };

        return $"{currencySymbol}{amount}";
    }

    private (string?, string?) ExtractPriceWithFallbacks(HtmlDocument doc)
    {
        string? price = null;
        string? currency = null;

        try
        {
            // Try 1: OpenGraph meta tags
            price = GetMetaTagContent(doc, "product:price:amount");
            currency = GetMetaTagContent(doc, "product:price:currency");
            if (!string.IsNullOrWhiteSpace(price) && !string.IsNullOrWhiteSpace(currency))
                return (price, currency);

            // Try 2: JSON-LD structured data
            var jsonLdNode = doc.DocumentNode.SelectSingleNode("//script[@type='application/ld+json']");
            if (jsonLdNode != null)
            {
                var jsonContent = jsonLdNode.InnerText;
                var priceMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"price\"\\s*:\\s*\"?([\\d.]+)\"?");
                if (priceMatch.Success)
                {
                    price = priceMatch.Groups[1].Value;
                    var currencyMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"priceCurrency\"\\s*:\\s*\"([A-Z]{3})\"");
                    currency = currencyMatch.Success ? currencyMatch.Groups[1].Value : "USD";
                    return (price, currency);
                }
            }

            // Try 3: Look for price in common HTML patterns
            var priceElement = doc.DocumentNode.SelectSingleNode("//span[@class='product-price'] | //span[@class='price'] | //div[@class='product-price'] | //*[contains(@class, 'price') and contains(text(), '$')]");
            if (priceElement != null)
            {
                var priceText = priceElement.InnerText?.Trim() ?? "";
                var priceNumberMatch = System.Text.RegularExpressions.Regex.Match(priceText, "([\\d.]+)");
                if (priceNumberMatch.Success)
                {
                    price = priceNumberMatch.Groups[1].Value;
                    currency = priceText.Contains("£") ? "GBP" : (priceText.Contains("€") ? "EUR" : "USD");
                    return (price, currency);
                }
            }

            // Try 4: Look for data attributes
            var dataElement = doc.DocumentNode.SelectSingleNode("//*[@data-price]");
            if (dataElement != null)
            {
                price = dataElement.GetAttributeValue("data-price", null);
                return (price, currency);
            }
        }
        catch
        {
            // Silently continue to next method
        }

        return (price, currency);
    }

    private (double?, int?) ExtractRatingFromStructuredData(HtmlDocument doc)
    {
        try
        {
            // Try 1: Look for all JSON-LD scripts and find rating data
            var jsonLdNodes = doc.DocumentNode.SelectNodes("//script[@type='application/ld+json']");
            if (jsonLdNodes != null)
            {
                foreach (var jsonLdNode in jsonLdNodes)
                {
                    var jsonContent = jsonLdNode.InnerText;
                    
                    // Try to extract rating from aggregateRating
                    if (jsonContent.Contains("aggregateRating") || jsonContent.Contains("ratingValue"))
                    {
                        var ratingMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"ratingValue\"\\s*:\\s*\"?([\\d.]+)\"?");
                        if (ratingMatch.Success && double.TryParse(ratingMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var rating))
                        {
                            var reviewMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"reviewCount\"\\s*:\\s*\"?(\\d+)\"?");
                            var reviewCount = reviewMatch.Success && int.TryParse(reviewMatch.Groups[1].Value, out var count) ? count : null;
                            return (rating, reviewCount);
                        }
                    }
                }
            }

            // Try 2: Look for rating in meta tags
            var ratingMeta = GetMetaTagContent(doc, "product:rating");
            if (!string.IsNullOrWhiteSpace(ratingMeta))
            {
                var finalRating = double.TryParse(ratingMeta, System.Globalization.CultureInfo.InvariantCulture, out var r) ? r : null;
                var reviewCountMeta = GetMetaTagContent(doc, "product:review_count");
                var finalReviewCount = int.TryParse(reviewCountMeta, out var rc) ? rc : null;
                return (finalRating, finalReviewCount);
            }

            // Try 3: Look for rating elements in HTML (stars, rating displays)
            var ratingElement = doc.DocumentNode.SelectSingleNode("//span[@class='rating'] | //*[@data-rating] | //div[@class='product-rating']");
            if (ratingElement != null)
            {
                var ratingAttr = ratingElement.GetAttributeValue("data-rating", null);
                if (!string.IsNullOrWhiteSpace(ratingAttr) && double.TryParse(ratingAttr, System.Globalization.CultureInfo.InvariantCulture, out var attrRating))
                {
                    return (attrRating, null);
                }

                var ratingText = ratingElement.InnerText?.Trim() ?? "";
                var ratingMatch = System.Text.RegularExpressions.Regex.Match(ratingText, "([\\d.]+)");
                if (ratingMatch.Success && double.TryParse(ratingMatch.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture, out var textRating))
                {
                    return (textRating, null);
                }
            }

            // Try 4: Look for review count
            var reviewElement = doc.DocumentNode.SelectSingleNode("//span[@class='review-count'] | //*[contains(text(), 'review')]");
            if (reviewElement != null)
            {
                var reviewText = reviewElement.InnerText?.Trim() ?? "";
                var reviewMatch = System.Text.RegularExpressions.Regex.Match(reviewText, "(\\d+)");
                if (reviewMatch.Success && int.TryParse(reviewMatch.Groups[1].Value, out var count))
                {
                    return (null, count);
                }
            }
        }
        catch
        {
            return (null, null);
        }

        return (null, null);
    }

    private string? ExtractProductSku(HtmlDocument doc)
    {
        try
        {
            // Look for SKU in meta tags
            var sku = GetMetaTagContent(doc, "product:sku");
            if (!string.IsNullOrWhiteSpace(sku))
                return sku;

            // Look for data-sku attributes
            var skuNode = doc.DocumentNode.SelectSingleNode("//*[@data-sku]");
            if (skuNode != null)
                return skuNode.GetAttributeValue("data-sku", null);

            return null;
        }
        catch
        {
            return null;
        }
    }

    private string? ExtractProductType(HtmlDocument doc)
    {
        try
        {
            // Look for product type in metadata
            var productType = GetMetaTagContent(doc, "product:category");
            if (string.IsNullOrWhiteSpace(productType))
            {
                // Try to find from breadcrumb or category elements
                var categoryNode = doc.DocumentNode.SelectSingleNode("//span[@class='product-category']");
                productType = categoryNode?.InnerText;
            }
            
            return productType;
        }
        catch
        {
            return null;
        }
    }

    private List<string> ExtractIngredients(HtmlDocument doc)
    {
        var ingredients = new List<string>();
        try
        {
            // Look for ingredients section - common patterns
            var ingredientNodes = doc.DocumentNode.SelectNodes("//div[contains(@class, 'ingredients')]//li | //div[contains(@class, 'ingredient')]");
            
            if (ingredientNodes != null)
            {
                foreach (var node in ingredientNodes)
                {
                    var text = node.InnerText?.Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                        ingredients.Add(text);
                }
            }
        }
        catch
        {
            // Silently fail
        }
        
        return ingredients;
    }

    private Dictionary<string, string> ExtractAdditionalInfo(HtmlDocument doc)
    {
        var info = new Dictionary<string, string>();
        try
        {
            // Extract size from meta tag
            var size = GetMetaTagContent(doc, "product:size");
            if (!string.IsNullOrWhiteSpace(size))
                info["Size"] = size;

            // Extract availability
            var availability = GetMetaTagContent(doc, "product:availability");
            if (!string.IsNullOrWhiteSpace(availability))
                info["Availability"] = availability;

            // Extract category
            var category = GetMetaTagContent(doc, "product:category");
            if (!string.IsNullOrWhiteSpace(category))
                info["Category"] = category;

            // Try to extract from JSON-LD
            var jsonLdNode = doc.DocumentNode.SelectSingleNode("//script[@type='application/ld+json']");
            if (jsonLdNode != null)
            {
                var jsonContent = jsonLdNode.InnerText;
                
                // Extract description if not already set
                if (!info.ContainsKey("Description"))
                {
                    var descMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"description\"\\s*:\\s*\"([^\"]+)\"");
                    if (descMatch.Success)
                        info["Description"] = descMatch.Groups[1].Value;
                }

                // Extract brand
                var brandMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"brand\"\\s*:\\s*\"([^\"]+)\"");
                if (brandMatch.Success && !info.ContainsKey("Brand"))
                    info["Brand"] = brandMatch.Groups[1].Value;

                // Extract product type
                var typeMatch = System.Text.RegularExpressions.Regex.Match(jsonContent, "\"productType\"\\s*:\\s*\"([^\"]+)\"");
                if (typeMatch.Success && !info.ContainsKey("Type"))
                    info["Type"] = typeMatch.Groups[1].Value;
            }

            // Try to find product specifications from common HTML patterns
            var specSections = new[] { "spec", "specification", "details", "specs", "attributes", "properties" };
            foreach (var specClass in specSections)
            {
                var specNodes = doc.DocumentNode.SelectNodes($"//div[contains(@class, '{specClass}')]");
                if (specNodes != null && specNodes.Count > 0)
                {
                    foreach (var spec in specNodes.Take(10))
                    {
                        // Try different patterns for label and value
                        var label = spec.SelectSingleNode(".//span[@class='spec-label'] | .//label | .//dt | .//strong")?.InnerText?.Trim();
                        var value = spec.SelectSingleNode(".//span[@class='spec-value'] | .//span | .//dd | .//td[2]")?.InnerText?.Trim();
                        
                        if (!string.IsNullOrWhiteSpace(label) && !string.IsNullOrWhiteSpace(value) && !info.ContainsKey(label))
                        {
                            info[label] = value;
                        }
                    }
                }
            }

            // Try to extract from tables
            var tableRows = doc.DocumentNode.SelectNodes("//table//tr");
            if (tableRows != null && tableRows.Count > 0)
            {
                foreach (var row in tableRows.Take(10))
                {
                    var cells = row.SelectNodes("./td | ./th");
                    if (cells != null && cells.Count >= 2)
                    {
                        var label = cells[0].InnerText?.Trim();
                        var value = cells[1].InnerText?.Trim();
                        
                        if (!string.IsNullOrWhiteSpace(label) && !string.IsNullOrWhiteSpace(value) && !info.ContainsKey(label))
                        {
                            info[label] = value;
                        }
                    }
                }
            }

            // Try dl/dt/dd patterns (definition list)
            var definitionLists = doc.DocumentNode.SelectNodes("//dt | //dd");
            if (definitionLists != null && definitionLists.Count > 0)
            {
                for (int i = 0; i < definitionLists.Count - 1; i += 2)
                {
                    var label = definitionLists[i].InnerText?.Trim();
                    var value = definitionLists[i + 1].InnerText?.Trim();
                    
                    if (!string.IsNullOrWhiteSpace(label) && !string.IsNullOrWhiteSpace(value) && !info.ContainsKey(label))
                    {
                        info[label] = value;
                    }
                }
            }

            // If still empty, try to extract from any structured data elements
            if (info.Count == 0)
            {
                // Look for common product info attributes
                var allElements = doc.DocumentNode.SelectNodes("//*[@data-product-*]");
                if (allElements != null)
                {
                    foreach (var elem in allElements.Take(5))
                    {
                        foreach (var attr in elem.Attributes)
                        {
                            if (attr.Name.StartsWith("data-product-"))
                            {
                                var key = attr.Name.Replace("data-product-", "");
                                if (!string.IsNullOrWhiteSpace(attr.Value))
                                    info[key] = attr.Value;
                            }
                        }
                    }
                }
            }
        }
        catch
        {
            // Silently fail
        }
        
        return info;
    }
}
