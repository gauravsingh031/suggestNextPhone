import { useState } from 'react'
import { createRoot } from 'react-dom/client'
import './popup.css'

type Alternative = {
  smartphoneId: string
  brand: string
  model: string
  lowestPrice: number | null
  overallScore: number
}

type Analysis = {
  smartphoneId: string
  brand: string
  model: string
  lowestPrice: number | null
  confidence: number
  strengths: string[]
  weaknesses: string[]
  alternatives: Alternative[]
}

const apiBase = 'http://localhost:5080'

async function identifyActivePage() {
  const tabs = await chrome.tabs.query({ active: true, currentWindow: true })
  const tab = tabs[0]
  if (!tab?.id) throw new Error('No active tab is available')

  const url = tab.url ?? ''
  if (!/^https?:\/\/(www\.)?(amazon\.|flipkart\.)/i.test(url))
    throw new Error('Open an Amazon or Flipkart smartphone listing.')

  const [injection] = await chrome.scripting.executeScript({
    target: { tabId: tab.id },
    func: () => document.body?.innerText.slice(0, 8000) ?? ''
  })
  const productText = injection.result as string
  const response = await fetch(`${apiBase}/api/extension/identify-phone`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ productText, pageUrl: url })
  })
  if (response.status === 404) throw new Error('The phone could not be matched reliably.')
  if (!response.ok) throw new Error('Nivora is currently unavailable.')
  return await response.json() as Analysis
}

function Popup() {
  const [manualQuery, setManualQuery] = useState('')
  const [analysis, setAnalysis] = useState<Analysis | null>(null)
  const [status, setStatus] = useState('')
  const [loading, setLoading] = useState(false)

  const identify = async () => {
    setLoading(true)
    setStatus('')
    try {
      setAnalysis(await identifyActivePage())
    } catch (caught) {
      setStatus(caught instanceof Error ? caught.message : 'Unable to identify this phone.')
    } finally {
      setLoading(false)
    }
  }

  const manualSearch = async (event: React.FormEvent) => {
    event.preventDefault()
    if (!manualQuery.trim()) return
    setLoading(true)
    setStatus('')
    try {
      const response = await fetch(`${apiBase}/api/extension/identify-phone`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ productText: manualQuery })
      })
      if (response.status === 404) throw new Error('No reliable phone match was found.')
      if (!response.ok) throw new Error('Nivora is currently unavailable.')
      setAnalysis(await response.json() as Analysis)
    } catch (caught) {
      setStatus(caught instanceof Error ? caught.message : 'Unable to search for this phone.')
    } finally {
      setLoading(false)
    }
  }

  return (
    <main className="popup-shell">
      <header><span className="mark">N</span><strong>Nivora</strong></header>
      <button className="primary" type="button" onClick={identify} disabled={loading}>
        {loading ? 'Analyzing...' : 'Analyze this listing'}
      </button>
      {status && <p className="status">{status}</p>}
      {analysis && (
        <section>
          <p className="brand">{analysis.brand}</p>
          <h1>{analysis.model}</h1>
          <p className="confidence">{Math.round(analysis.confidence * 100)}% confidence</p>
          {analysis.strengths.length > 0 && <p><strong>Strength:</strong> {analysis.strengths.join('; ')}</p>}
          {analysis.weaknesses.length > 0 && <p><strong>Weakness:</strong> {analysis.weaknesses.join('; ')}</p>}
          {analysis.alternatives.length > 0 && (
            <div><h2>Alternatives</h2>{analysis.alternatives.map((phone) => (
              <div className="alternative" key={phone.smartphoneId}>{phone.brand} {phone.model}</div>
            ))}</div>
          )}
        </section>
      )}
      <form onSubmit={manualSearch}>
        <input
          value={manualQuery}
          onChange={(event) => setManualQuery(event.target.value)}
          placeholder="Manual phone search"
          aria-label="Manual phone search"
        />
      </form>
      <a href={`${apiBase.replace(':5080', ':5173')}/phone/${analysis?.smartphoneId ?? ''}`} target="_blank" rel="noreferrer">
        Open full analysis
      </a>
    </main>
  )
}

createRoot(document.getElementById('root')!).render(<Popup />)
