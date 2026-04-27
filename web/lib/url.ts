export const ALPHABET = "abcdefghijkmnpqrstuvwxyz23456789";

export const SAMPLE_URLS: readonly string[] = [
  "https://research.example.com/papers/2026/distributed-consensus-in-low-bandwidth-environments-final-revision-v3.pdf",
  "https://docs.acme.dev/api/v2/reference/endpoints/users/authentication/multi-factor-recovery-flow",
  "https://github.com/observability/otel-collector/blob/main/exporter/prometheusremotewriteexporter/helper.go",
];

export function randomSlug(n = 7): string {
  return Array.from(
    { length: n },
    () => ALPHABET[Math.floor(Math.random() * ALPHABET.length)]
  ).join("");
}

export function normalizeUrl(input: string): string {
  const trimmed = input.trim();
  return /^https?:\/\//i.test(trimmed) ? trimmed : `https://${trimmed}`;
}

export function isValidUrl(input: string): boolean {
  if (!input.trim()) return false;
  try {
    const u = new URL(normalizeUrl(input));
    return !!u.hostname && u.hostname.includes(".");
  } catch {
    return false;
  }
}
