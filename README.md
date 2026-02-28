# Product Page Parser MVP

A full-stack application for scraping product data from Charlotte Tilbury's website. Features a .NET 8 backend API and React 18 frontend.

## Prerequisites

- **.NET 8 SDK** - [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **Node.js 18+** - [Download](https://nodejs.org/)

## Project Structure

```
Task/
├── Models/                    # C# models
│   ├── Product.cs
│   └── ScrapeRequest.cs
├── Services/
│   └── ScraperService.cs      # Core scraping logic
├── Controllers/
│   └── ScraperController.cs   # API endpoint
├── Program.cs                 # Backend configuration
├── ProductScraper.csproj
├── frontend/                  # React application
│   ├── src/
│   │   ├── App.jsx
│   │   ├── App.css
│   │   └── main.jsx
│   ├── package.json
│   ├── vite.config.js
│   └── index.html
└── README.md
```

## Setup Instructions

### 1. Backend (.NET 8)

```bash
cd Task
dotnet run
```

The API will start on `http://localhost:5000`

### 2. Frontend (React 18)

```bash
cd Task/frontend
npm install
npm run dev
```

The app will open at `http://localhost:5173`

## Usage Example

Once both the backend and frontend are running, you can scrape a Charlotte Tilbury product:

**URL:**
```
https://www.charlottetilbury.com/us/product/charlottes-magic-cream-30ml-duo
```

**Steps:**
1. Open the React app at `http://localhost:5173`
2. Paste the product URL into the input field
3. Click "Extract Data"
4. View the scraped product information

**API Response:**
```json
{
  "title": "Charlotte's Magic Cream 30ml Duo",
  "description": "The cult-classic moisturizer duo",
  "imageUrl": "https://...",
  "price": "$99.00",
  "brand": "Charlotte Tilbury",
  "url": "https://www.charlottetilbury.com/us/product/charlottes-magic-cream-30ml-duo"
}
```

## Important

⚠️ **Domain Restriction:** This scraper only works with URLs from **charlottetilbury.com**. Attempting to scrape from other domains will return a validation error.

## Technologies

**Backend:**
- .NET 8 with ASP.NET Core
- HtmlAgilityPack for HTML parsing
- Standard HttpClient for requests

**Frontend:**
- React 18 with functional components
- Vite development server
- Pure CSS (no UI libraries)
- Fetch API for HTTP requests

## Notes

- Simple, readable code following junior-mid level developer practices
- No over-engineering: minimal dependencies and straightforward architecture
- Error handling with clear messages
- Fully responsive design for mobile, tablet, and desktop
