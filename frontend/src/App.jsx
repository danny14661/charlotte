import { useState } from 'react';
import './App.css';

export default function App() {
  const [url, setUrl] = useState('');
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [product, setProduct] = useState(null);
  const [activeTab, setActiveTab] = useState('overview');

  const handleSubmit = async (e) => {
    e.preventDefault();
    
    if (!url.trim()) {
      setError('Please enter a URL');
      return;
    }

    setLoading(true);
    setError('');
    setProduct(null);
    setActiveTab('overview');

    try {
      const response = await fetch('http://localhost:5000/api/scraper', {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
        },
        body: JSON.stringify({ url: url.trim() }),
      });

      if (!response.ok) {
        const errorData = await response.json();
        throw new Error(errorData.error || 'Failed to scrape product');
      }

      const data = await response.json();
      setProduct(data);
      setUrl('');
    } catch (err) {
      setError(err.message || 'An error occurred while scraping');
    } finally {
      setLoading(false);
    }
  };

  const renderRating = (rating, reviewCount) => {
    if (!rating) return <span className="no-rating">No ratings yet</span>;
    
    return (
      <div className="rating-container">
        <div className="stars">
          {'★'.repeat(Math.floor(rating))}
          {rating % 1 !== 0 && '½'}
          {'☆'.repeat(5 - Math.ceil(rating))}
        </div>
        <span className="rating-value">{rating.toFixed(1)}/5</span>
        {reviewCount && <span className="review-count">({reviewCount} reviews)</span>}
      </div>
    );
  };

  const renderTabContent = () => {
    if (!product) return null;

    switch (activeTab) {
      case 'overview':
        return (
          <div className="tab-content">
            <div className="product-overview">
              <div className="product-image-section">
                {product.imageUrl ? (
                  <img 
                    src={product.imageUrl} 
                    alt={product.title}
                    className="product-image-large"
                    onError={(e) => {
                      e.target.style.display = 'none';
                      if (e.target.nextElementSibling) {
                        e.target.nextElementSibling.style.display = 'flex';
                      }
                    }}
                  />
                ) : null}
                <div className="product-image-placeholder" style={product.imageUrl ? {display: 'none'} : {display: 'flex'}}>
                  <p style={{fontSize: '3rem', margin: 0}}>📷</p>
                  <p>Image not available</p>
                </div>
              </div>
              
              <div className="product-info-section">
                <div className="product-brand">{product.brand}</div>
                <h2 className="product-title">{product.title}</h2>
                
                <div className="rating-section">
                  {renderRating(product.rating, product.reviewCount)}
                </div>

                <div className="price-section">
                  <span className="price-label">Price:</span>
                  <span className="price-value">{product.price || 'Not available'}</span>
                </div>

                {product.sku && (
                  <div className="sku-section">
                    <span className="sku-label">SKU:</span>
                    <span className="sku-value">{product.sku}</span>
                  </div>
                )}

                {product.productType && (
                  <div className="type-section">
                    <span className="type-label">Product Type:</span>
                    <span className="type-value">{product.productType}</span>
                  </div>
                )}

                <p className="product-description">
                  {product.description}
                </p>

                <a 
                  href={product.url}
                  target="_blank"
                  rel="noopener noreferrer"
                  className="button-view"
                >
                  View on Website
                </a>
              </div>
            </div>
          </div>
        );

      case 'details':
        try {
          const hasDetails = product.sku || product.productType || product.brand || product.price || (product.additionalInfo && Object.keys(product.additionalInfo).length > 0);
          
          return (
            <div className="tab-content">
              <div className="details-section">
                {hasDetails ? (
                  <>
                    <div className="details-grid">
                      {product.sku && (
                        <div className="detail-item">
                          <label>SKU</label>
                          <p>{product.sku}</p>
                        </div>
                      )}
                      {product.productType && (
                        <div className="detail-item">
                          <label>Product Type</label>
                          <p>{product.productType}</p>
                        </div>
                      )}
                      <div className="detail-item">
                        <label>Brand</label>
                        <p>{product.brand}</p>
                      </div>
                      <div className="detail-item">
                        <label>Price</label>
                        <p>{product.price}</p>
                      </div>
                    </div>

                    {product.additionalInfo && Object.keys(product.additionalInfo).length > 0 && (
                      <>
                        <h3>Additional Information</h3>
                        <div className="details-grid">
                          {Object.entries(product.additionalInfo).map(([key, value]) => {
                            if (!key || !value) return null;
                            return (
                              <div key={key} className="detail-item">
                                <label>{String(key)}</label>
                                <p>{String(value)}</p>
                              </div>
                            );
                          })}
                        </div>
                      </>
                    )}
                  </>
                ) : (
                  <p className="no-data">No additional details available for this product</p>
                )}
              </div>
            </div>
          );
        } catch (error) {
          console.error('Error rendering details tab:', error);
          return (
            <div className="tab-content">
              <p className="no-data">Error loading details. Please try again.</p>
            </div>
          );
        }

      case 'ingredients':
        return (
          <div className="tab-content">
            {product.ingredients && product.ingredients.length > 0 ? (
              <div className="ingredients-section">
                <h3>Ingredients</h3>
                <ul className="ingredients-list">
                  {product.ingredients.map((ingredient, index) => (
                    <li key={index}>{ingredient}</li>
                  ))}
                </ul>
              </div>
            ) : (
              <p className="no-data">No ingredients information available</p>
            )}
          </div>
        );

      case 'ratings':
        return (
          <div className="tab-content">
            <div className="ratings-section">
              <h3>Product Ratings</h3>
              {product.rating ? (
                <div className="ratings-display">
                  <div className="large-rating">
                    <div className="rating-number">{product.rating.toFixed(1)}</div>
                    <div className="rating-stars">{renderRating(product.rating, product.reviewCount)}</div>
                  </div>
                  {product.reviewCount && (
                    <p className="review-info">Based on {product.reviewCount} customer reviews</p>
                  )}
                </div>
              ) : (
                <p className="no-data">No rating information available for this product</p>
              )}
            </div>
          </div>
        );

      default:
        return null;
    }
  };

  const tabs = [
    { id: 'overview', label: 'Overview', icon: '📋' },
    { id: 'details', label: 'Details', icon: '📋' },
    { id: 'ingredients', label: 'Ingredients', icon: '🧪' },
    { id: 'ratings', label: 'Ratings', icon: '⭐' },
  ];

  return (
    <div className="container">
      <header className="header">
        <h1>Product Scraper</h1>
        <p>Extract detailed product data from Charlotte Tilbury</p>
      </header>

      <main className="main">
        <form onSubmit={handleSubmit} className="form">
          <div className="form-group">
            <label htmlFor="url">Product URL</label>
            <input
              id="url"
              type="text"
              placeholder="https://www.charlottetilbury.com/us/product/..."
              value={url}
              onChange={(e) => setUrl(e.target.value)}
              disabled={loading}
              className="input"
            />
          </div>
          <button 
            type="submit" 
            disabled={loading} 
            className="button-submit"
          >
            {loading ? 'Scraping...' : 'Extract Data'}
          </button>
        </form>

        {error && (
          <div className="error-message">
            <strong>Error:</strong> {error}
          </div>
        )}

        {product && (
          <div className="product-container">
            <div className="tabs-header">
              {tabs.map(tab => (
                <button
                  key={tab.id}
                  className={`tab-button ${activeTab === tab.id ? 'active' : ''}`}
                  onClick={() => setActiveTab(tab.id)}
                >
                  <span className="tab-icon">{tab.icon}</span> {tab.label}
                </button>
              ))}
            </div>
            
            <div className="tabs-content">
              {renderTabContent()}
            </div>
          </div>
        )}

        {!product && !error && !loading && (
          <div className="placeholder">
            <p>Enter a Charlotte Tilbury product URL above to get started</p>
          </div>
        )}
      </main>
    </div>
  );
}
