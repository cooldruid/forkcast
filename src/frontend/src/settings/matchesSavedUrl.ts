export function matchesSavedUrl(typed: string, saved: string): boolean {
  const url = typed.trim()
  return URL.canParse(url) && URL.canParse(saved) && withTrailingSlash(url) === withTrailingSlash(saved)
}

function withTrailingSlash(value: string): string {
  const { href } = new URL(value)
  return href.endsWith('/') ? href : `${href}/`
}
