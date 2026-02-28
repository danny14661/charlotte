# Product Scraper Frontend

A simple React 18 frontend for extracting product data from Charlotte Tilbury's website.

## Requirements

- Node.js 18+ with npm or yarn

## Project Structure

```
frontend/
├── src/
│   ├── App.jsx           # Main component with form, state, and API integration
│   ├── App.css           # All styling (no external UI libraries)
│   └── main.jsx          # React entry point
├── index.html            # HTML entry point
├── vite.config.js        # Vite configuration
├── package.json          # Dependencies
└── README.md             # This file
```

## Getting Started

### 1. Install Dependencies

```bash
npm install
```

### 2. Start Development Server

```bash
npm run dev
```

The app will automatically open at `http://localhost:5173`

### 3. Build for Production

```bash
npm run build
```

### 4. Preview Production Build

```bash
npm run preview
```

## Features

- **Single-page application** with all functionality in App.jsx
- **Clean state management** using React hooks (useState)
- **Form input** for Charlotte Tilbury product URLs
- **Loading state** showing "Scraping..." text
- **Error handling** with clear error messages
- **Product display** with:
  - Product image (40% width)
  - Brand, title, price, description (60% width)
  - "View on Website" button linking to the original URL
- **Fully responsive** - adapts to mobile, tablet, and desktop
- **No external UI libraries** - all custom CSS with flexbox layout

## API Integration

The frontend communicates with the .NET backend API:

```
POST http://localhost:5000/api/scraper
```

**Request:**
```json
{
  "url": "https://www.charlottetilbury.com/us/product/..."
}
```

**Response:**
```json
{
  "title": "Product Name",
  "description": "Product description",
  "imageUrl": "https://...",
  "price": "$99.00",
  "brand": "Charlotte Tilbury",
  "url": "https://..."
}
```

## Design

- **Background:** Light gray (#f7f9fc)
- **Cards:** White with subtle shadows
- **Accent Color:** Charlotte Tilbury-esque brown (#aa7f5e) for the CTA button
- **Typography:** System fonts for modern, clean look
- **Animations:** Smooth transitions and slide-in effects

## Technologies

- **React 18** - UI framework with functional components
- **Vite** - Fast build tool and dev server
- **Fetch API** - Standard HTTP requests
- **CSS3** - Flexbox layout and responsive design
- **ES Modules** - Modern JavaScript modules

## Notes

- Make sure the .NET backend is running on `http://localhost:5000` before testing
- The app is CORS-enabled in the backend for `localhost:5173`
- All state is managed at the App level - no prop drilling needed
- Clean, readable code following junior-mid level developer practices
