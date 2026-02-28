using Microsoft.AspNetCore.Mvc;
using ProductScraper.Models;
using ProductScraper.Services;

namespace ProductScraper.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ScraperController : ControllerBase
{
    private readonly ScraperService _scraperService;

    public ScraperController(ScraperService scraperService)
    {
        _scraperService = scraperService;
    }

    [HttpPost]
    public async Task<ActionResult<Product>> ScrapeProduct([FromBody] ScrapeRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Url))
        {
            return BadRequest(new { error = "URL is required" });
        }

        try
        {
            var product = await _scraperService.ScrapeProductAsync(request.Url);
            return Ok(product);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { error = "An unexpected error occurred", details = ex.Message });
        }
    }
}
