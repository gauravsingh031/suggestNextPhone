export function extractPhoneIdentity(documentText: string) {
  const normalized = documentText.replace(/\s+/g, ' ').trim();
  if (!normalized) return null;

  const knownBrands = ['Samsung', 'Xiaomi', 'Redmi', 'Google', 'Pixel', 'OnePlus'];
  const brand = knownBrands.find((candidate) =>
    normalized.toLowerCase().includes(candidate.toLowerCase()));
  if (!brand) return null;

  const titleMatch = normalized.match(/.{0,80}(?:Samsung|Xiaomi|Redmi|Google|Pixel|OnePlus).{0,100}/i);
  return titleMatch?.[0]?.slice(0, 180) ?? `${brand} smartphone`;
}
