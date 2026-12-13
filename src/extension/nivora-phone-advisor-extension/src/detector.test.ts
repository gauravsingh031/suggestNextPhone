import { describe, expect, it } from 'vitest'
import { extractPhoneIdentity } from './detector'

describe('extension phone detection', () => {
  it('identifies a known brand from product text', () => {
    expect(extractPhoneIdentity('Samsung Galaxy A35 5G 8GB 128GB')).toContain('Samsung')
  })

  it('returns null for unknown product text', () => {
    expect(extractPhoneIdentity('Wireless Bluetooth speaker')).toBeNull()
  })

  it('requires non-empty text', () => {
    expect(extractPhoneIdentity('   ')).toBeNull()
  })
})
