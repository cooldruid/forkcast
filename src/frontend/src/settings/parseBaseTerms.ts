export function parseBaseTerms(text: string): string[] {
  const terms = new Map<string, string>()

  for (const term of text.split(/[,\n]/).map((part) => part.trim())) {
    const key = term.toLowerCase()
    if (term.length > 0 && !terms.has(key)) {
      terms.set(key, term)
    }
  }

  return [...terms.values()]
}
