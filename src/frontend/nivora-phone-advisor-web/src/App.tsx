import { useEffect, useState } from 'react'
import { Link, Route, Routes, useParams, useSearchParams } from 'react-router-dom'
import './App.css'

type Variant = { id: string; ramGb: number; storageGb: number; color: string | null; price: number | null; priceVerifiedAt: string | null }
type CategoryScore = { category: string; score: number | null; evidenceStatus: string }
type Recommendation = {
  smartphoneId: string
  brand: string
  model: string
  lowestPrice: number | null
  overallScore: number
  confidence: number
  categoryScores: CategoryScore[]
  strengths: string[]
  weaknesses: string[]
  explanation: string
  priceVerifiedAt: string | null
}
type Detail = {
  id: string
  brand: string
  model: string
  lowestPrice: number | null
  modelNumber: string | null
  releaseDate: string | null
  operatingSystem: string
  processor: string | null
  batteryCapacityMah: number | null
  chargingWattage: number | null
  displaySizeInches: number | null
  displayTechnology: string | null
  refreshRateHz: number | null
  rearCameraSpecifications: string | null
  frontCameraSpecifications: string | null
  softwareUpdatePolicy: string | null
  variants: Variant[]
  prices: Array<{ id: string; retailer: string; price: number; currency: string; productUrl: string | null; lastVerifiedAt: string }>
  priceVerifiedAt: string | null
}
type ReviewCategory = {
  category: string
  positiveCount: number
  negativeCount: number
  neutralCount: number
  confidence: number
  supportingEvidence: string[]
  evidenceItems?: Array<{ source: string; sourceUrl: string; sentiment: string; quote: string }>
  summary: string
}
type ReviewAnalysis = {
  analysisMode: string
  isBasicAnalysis?: boolean
  providerStatus?: string
  providerMessage?: string | null
  fromCache?: boolean
  reviewsRetrievedAt?: string | null
  categories: ReviewCategory[]
  reviews: Array<{ source: string; sourceUrl: string; title: string }>
}

const apiBase = import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5080'

function formatPrice(value: number | null) {
  return value == null
    ? 'Price not available'
    : new Intl.NumberFormat('en-IN', { style: 'currency', currency: 'INR', maximumFractionDigits: 0 }).format(value)
}

function Shell({ children }: { children: React.ReactNode }) {
  return (
    <main className="shell">
      <header className="nav">
        <Link className="brand" to="/"><span className="brand-mark">N</span><span>Nivora</span></Link>
        <nav className="main-nav">
          <Link to="/">Discover</Link>
          <Link to="/reviews">Review explorer</Link>
        </nav>
        <span className="seed-badge">Development seed data</span>
      </header>
      {children}
    </main>
  )
}

function HomePage() {
  const [minPrice, setMinPrice] = useState('20000')
  const [maxPrice, setMaxPrice] = useState('30000')
  const [brand, setBrand] = useState('')
  const [camera, setCamera] = useState(90)
  const [battery, setBattery] = useState(85)
  const [gaming, setGaming] = useState(40)
  const [display, setDisplay] = useState(70)
  const [software, setSoftware] = useState(80)
  const [recommendations, setRecommendations] = useState<Recommendation[]>([])
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')

  const submit = async (event: React.FormEvent) => {
    event.preventDefault()
    setLoading(true)
    setError('')
    try {
      const response = await fetch(`${apiBase}/api/recommendations/search`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          minBudget: Number(minPrice), maxBudget: Number(maxPrice),
          brands: brand ? [brand] : null,
          cameraWeight: camera, batteryWeight: battery, gamingWeight: gaming,
          displayWeight: display, softwareWeight: software,
        }),
      })
      if (!response.ok) {
        const body = await response.json().catch(() => null)
        throw new Error(body?.message ?? 'Unable to generate recommendations')
      }
      setRecommendations(await response.json())
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Unable to generate recommendations')
    } finally {
      setLoading(false)
    }
  }

  const priorities = [
    ['Camera', camera, setCamera], ['Battery', battery, setBattery],
    ['Gaming', gaming, setGaming], ['Display', display, setDisplay],
    ['Software', software, setSoftware],
  ] as const

  return (
    <Shell>
      <section className="hero">
        <p className="eyebrow">Personalized smartphone discovery</p>
        <h1>Find Your Perfect Smartphone</h1>
        <p className="subtitle">Compare specifications, understand available evidence, and choose with confidence.</p>
        <form className="search-panel recommendation-form" onSubmit={submit}>
          <label>Minimum budget<input type="number" min="0" value={minPrice} onChange={(event) => setMinPrice(event.target.value)} /></label>
          <label>Maximum budget<input type="number" min="0" value={maxPrice} onChange={(event) => setMaxPrice(event.target.value)} /></label>
          <label>Preferred brand
            <select value={brand} onChange={(event) => setBrand(event.target.value)}>
              <option value="">Any brand</option><option>Samsung</option><option>Xiaomi</option><option>Google</option><option>OnePlus</option>
            </select>
          </label>
          <button type="submit" disabled={loading}>{loading ? 'Ranking...' : 'Get recommendations'}</button>
          <div className="priority-grid">
            {priorities.map(([name, value, setValue]) => (
              <label key={name}><span>{name}<strong>{value}%</strong></span>
                <input type="range" min="0" max="100" value={value} onChange={(event) => setValue(Number(event.target.value))} />
              </label>
            ))}
          </div>
        </form>
      </section>
      <section className="results">
        {error && <div className="status error">{error}</div>}
        {recommendations.length > 0 && (
          <>
            <div className="section-heading"><div><p className="eyebrow">Top matches</p><h2>Recommended for you</h2></div></div>
            <div className="phone-grid">
              {recommendations.map((phone, index) => (
                <article className="phone-card recommendation-card" key={phone.smartphoneId}>
                  <div className="phone-top"><span className="brand-name">{phone.brand}</span><span className="rank">#{index + 1}</span></div>
                  <h3><Link className="phone-link" to={`/phone/${phone.smartphoneId}`}>{phone.model}</Link></h3>
                  <p className="price">{formatPrice(phone.lowestPrice)}</p>
                  <div className="score-row"><span><strong>{phone.overallScore}</strong> match score</span><span>{Math.round(phone.confidence * 100)}% confidence</span></div>
                  <div className="category-scores">
                    {phone.categoryScores.map((category) => <div key={category.category}><span>{category.category}</span><strong>{category.score == null ? 'N/A' : category.score}</strong></div>)}
                  </div>
                  {phone.strengths.length > 0 && <p className="insight"><strong>Strength:</strong> {phone.strengths.join('; ')}</p>}
                  {phone.weaknesses.length > 0 && <p className="insight"><strong>Weakness:</strong> {phone.weaknesses.join('; ')}</p>}
                  <p className="explanation">{phone.explanation}</p>
                  <Link className="detail-link" to={`/phone/${phone.smartphoneId}`}>View full details</Link>
                </article>
              ))}
            </div>
          </>
        )}
      </section>
    </Shell>
  )
}

function DetailPage() {
  const { id } = useParams()
  const [detail, setDetail] = useState<Detail | null>(null)
  const [error, setError] = useState('')

  useEffect(() => {
    if (!id) return
    fetch(`${apiBase}/api/smartphones/${id}/detail`)
      .then(async (response) => {
        if (!response.ok) throw new Error('Smartphone details are unavailable')
        setDetail(await response.json())
      })
      .catch((caught) => setError(caught instanceof Error ? caught.message : 'Unable to load details'))
  }, [id])

  if (error) return <Shell><section className="page-content"><div className="status error">{error}</div></section></Shell>
  if (!detail) return <Shell><section className="page-content"><div className="status">Loading smartphone details...</div></section></Shell>

  return (
    <Shell>
      <section className="page-content detail-page">
        <Link className="back-link" to="/">← Back to recommendations</Link>
        <div className="detail-heading">
          <div><p className="eyebrow">{detail.brand}</p><h1>{detail.model}</h1><p>{detail.operatingSystem}{detail.releaseDate ? ` • Released ${detail.releaseDate}` : ''}</p></div>
          <div className="detail-price"><span>Lowest seed price</span><strong>{formatPrice(detail.prices[0]?.price ?? null)}</strong></div>
        </div>
        <div className="detail-grid">
          <article><p className="eyebrow">Overview</p><h2>Specifications</h2>
            <dl className="spec-list">
              <div><dt>Processor</dt><dd>{detail.processor ?? 'Not available'}</dd></div>
              <div><dt>Battery</dt><dd>{detail.batteryCapacityMah ? `${detail.batteryCapacityMah} mAh` : 'Not available'}</dd></div>
              <div><dt>Charging</dt><dd>{detail.chargingWattage ? `${detail.chargingWattage} W` : 'Not available'}</dd></div>
              <div><dt>Display</dt><dd>{detail.displaySizeInches ? `${detail.displaySizeInches}" ${detail.displayTechnology ?? ''}` : 'Not available'}</dd></div>
              <div><dt>Refresh rate</dt><dd>{detail.refreshRateHz ? `${detail.refreshRateHz} Hz` : 'Not available'}</dd></div>
              <div><dt>Rear camera</dt><dd>{detail.rearCameraSpecifications ?? 'Not available'}</dd></div>
              <div><dt>Front camera</dt><dd>{detail.frontCameraSpecifications ?? 'Not available'}</dd></div>
              <div><dt>Software support</dt><dd>{detail.softwareUpdatePolicy ?? 'Not available'}</dd></div>
            </dl>
          </article>
          <aside>
            <article><p className="eyebrow">Variants</p>
              {detail.variants.map((variant) => <div className="variant-row" key={variant.id}><strong>{variant.ramGb} GB / {variant.storageGb} GB</strong><span>{formatPrice(variant.price)}</span></div>)}
            </article>
            <article><p className="eyebrow">Price information</p>
              {detail.prices.length === 0 ? <p>Not available</p> : detail.prices.map((price) => (
                <div className="variant-row" key={price.id}><div><strong>{price.retailer}</strong><small>Verified {new Date(price.lastVerifiedAt).toLocaleDateString()}</small></div><span>{formatPrice(price.price)}</span></div>
              ))}
            </article>
            <Link className="compare-link" to={`/compare?ids=${detail.id}`}>Compare this phone</Link>
          </aside>
        </div>
      </section>
    </Shell>
  )
}

function ComparePage() {
  const [params] = useSearchParams()
  const [phones, setPhones] = useState<Detail[] | null>(null)
  useEffect(() => {
    const ids = params.get('ids')?.split(',').filter(Boolean).slice(0, 3) ?? []
    if (ids.length === 0) { setPhones([]); return }
    fetch(`${apiBase}/api/smartphones/compare`, {
      method: 'POST', headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify({ smartphoneIds: ids }),
    }).then(async (response) => setPhones(await response.json()))
  }, [params])

  return (
    <Shell>
      <section className="page-content">
        <p className="eyebrow">Side-by-side</p><h1>Compare smartphones</h1>
        {phones?.length === 0 && <div className="status">Choose up to three phones from recommendations or phone details.</div>}
        {phones && phones.length > 0 && (
          <div className="comparison-grid">
            {phones.map((phone) => (
              <article key={phone.id}>
                <span>{phone.brand}</span><h3><Link className="phone-link" to={`/phone/${phone.id}`}>{phone.model}</Link></h3>
                <dl>
                  <div><dt>Price</dt><dd>{formatPrice(phone.lowestPrice)}</dd></div>
                  <div><dt>Processor</dt><dd>{phone.processor ?? 'Not available'}</dd></div>
                  <div><dt>Battery</dt><dd>{phone.batteryCapacityMah ? `${phone.batteryCapacityMah} mAh` : 'Not available'}</dd></div>
                  <div><dt>Charging</dt><dd>{phone.chargingWattage ? `${phone.chargingWattage} W` : 'Not available'}</dd></div>
                  <div><dt>Display</dt><dd>{phone.displaySizeInches ? `${phone.displaySizeInches}"` : 'Not available'}</dd></div>
                  {phone.variants.map((variant) => <div key={variant.id}><dt>Memory</dt><dd>{variant.ramGb} GB / {variant.storageGb} GB</dd></div>)}
                </dl>
              </article>
            ))}
          </div>
        )}
      </section>
    </Shell>
  )
}

function ReviewsPage() {
  const [query, setQuery] = useState('')
  const [analysis, setAnalysis] = useState<ReviewAnalysis | null>(null)
  const [loading, setLoading] = useState(false)
  const [error, setError] = useState('')
  const search = async (event: React.FormEvent) => {
    event.preventDefault()
    if (!query.trim()) return
    setLoading(true); setError('')
    try {
      const response = await fetch(`${apiBase}/api/reviews/search`, {
        method: 'POST', headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ smartphoneModel: query }),
      })
      if (!response.ok) throw new Error('Unable to retrieve review evidence')
      setAnalysis(await response.json())
    } catch (caught) {
      setError(caught instanceof Error ? caught.message : 'Unable to retrieve review evidence')
    } finally { setLoading(false) }
  }
  return (
    <Shell>
      <section className="page-content">
        <p className="eyebrow">Review explorer</p><h1>Search available review evidence</h1>
        <form className="review-search" onSubmit={search}>
          <input value={query} onChange={(event) => setQuery(event.target.value)} placeholder="Does this phone heat during gaming?" />
          <button type="submit" disabled={loading}>{loading ? 'Searching...' : 'Search reviews'}</button>
        </form>
        {error && <div className="status error">{error}</div>}
        {analysis && (
          <div className="review-results">
            <p className="analysis-mode">
              {analysis.analysisMode}
              {analysis.isBasicAnalysis && ' — a simple keyword heuristic, less accurate than AI analysis'}
              {analysis.fromCache && analysis.reviewsRetrievedAt && ` · stored reviews from ${new Date(analysis.reviewsRetrievedAt).toLocaleDateString()}`}
            </p>
            {analysis.providerStatus && analysis.providerStatus !== 'Available' && (
              <div className="status error">Review source status: {analysis.providerStatus}. {analysis.providerMessage}</div>
            )}
            {analysis.reviews.length === 0 && <div className="status">{analysis.providerMessage ?? 'No review evidence was returned.'} Insufficient evidence.</div>}
            {analysis.categories.map((category) => (
              <article className="review-category" key={category.category}>
                <div><h3>{category.category}</h3><p>{category.summary}</p></div>
                <div className="sentiment-counts"><span>Positive {category.positiveCount}</span><span>Negative {category.negativeCount}</span><span>Neutral {category.neutralCount}</span></div>
                {category.evidenceItems && category.evidenceItems.length > 0 && (
                  <ul className="evidence-quotes">
                    {category.evidenceItems.map((item) => (
                      <li key={`${item.sourceUrl}-${item.quote}`}><q>{item.quote}</q> <a href={item.sourceUrl} target="_blank" rel="noreferrer">{item.source}</a> ({item.sentiment})</li>
                    ))}
                  </ul>
                )}
              </article>
            ))}
          </div>
        )}
      </section>
    </Shell>
  )
}

export default function App() {
  return (
    <Routes>
      <Route path="/" element={<HomePage />} />
      <Route path="/phone/:id" element={<DetailPage />} />
      <Route path="/compare" element={<ComparePage />} />
      <Route path="/reviews" element={<ReviewsPage />} />
    </Routes>
  )
}
