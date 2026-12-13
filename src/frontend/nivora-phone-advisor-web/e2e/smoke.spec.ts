import { test, expect } from '@playwright/test'

test('discovery page renders', async ({ page }) => {
  await page.goto('/')
  await expect(page.getByRole('heading', { name: 'Find Your Perfect Smartphone' })).toBeVisible()
  await expect(page.getByRole('button', { name: 'Get recommendations' })).toBeVisible()
})

test('review explorer route renders', async ({ page }) => {
  await page.goto('/reviews')
  await expect(page.getByRole('heading', { name: 'Search available review evidence' })).toBeVisible()
})
