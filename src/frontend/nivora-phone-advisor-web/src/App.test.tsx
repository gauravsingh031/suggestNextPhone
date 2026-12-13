import { render, screen } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { describe, expect, it, vi } from 'vitest'
import App from './App'

describe('Nivora Phase 4 routes', () => {
  it('renders the discovery page', () => {
    vi.stubGlobal('fetch', vi.fn())
    render(<MemoryRouter initialEntries={['/']}><App /></MemoryRouter>)
    expect(screen.getByRole('heading', { name: 'Find Your Perfect Smartphone' })).toBeTruthy()
  })

  it('renders the review explorer route', () => {
    vi.stubGlobal('fetch', vi.fn())
    render(<MemoryRouter initialEntries={['/reviews']}><App /></MemoryRouter>)
    expect(screen.getByRole('heading', { name: 'Search available review evidence' })).toBeTruthy()
  })

  it('renders an empty comparison state', () => {
    vi.stubGlobal('fetch', vi.fn())
    render(<MemoryRouter initialEntries={['/compare']}><App /></MemoryRouter>)
    expect(screen.getByRole('heading', { name: 'Compare smartphones' })).toBeTruthy()
  })
})
