import type { BatchTrace } from '../../api/diagnostics/BatchTrace'
import { formatPercent } from '../../diagnostics/format'
import { BeliefTraceView } from './BeliefTraceView'

interface BatchTraceViewProps {
  trace: BatchTrace
}

export function BatchTraceView({ trace }: BatchTraceViewProps) {
  return (
    <>
      <section>
        <h3>Queries</h3>
        <table className="debug-table">
          <thead>
            <tr>
              <th>Query</th>
              <th className="number" title="Weight of the sampled hypothesis">Weight</th>
              <th className="number" title="Found / valid / selected">F / V / S</th>
            </tr>
          </thead>
          <tbody>
            {trace.queries.map((query) => (
              <tr key={query.text} className={query.isSearched ? undefined : 'ineligible'}>
                <td>
                  {query.isFallback && <span className="debug-tag">fallback</span>}
                  {query.text}
                </td>
                <td className="number">{formatPercent(query.weight)}</td>
                <td className="number">
                  {query.isSearched ? `${query.found} / ${query.valid} / ${query.selected}` : 'not run'}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </section>
      <section>
        <h3>Recipes found ({trace.candidates.length})</h3>
        <ul className="debug-candidates">
          {trace.candidates.map((candidate, index) => (
            <li key={`${candidate.url}-${index}`} className={`outcome-${candidate.outcome}`}>
              <span className="debug-tag">{candidate.outcome}</span>
              <a href={candidate.url} target="_blank" rel="noreferrer">
                {candidate.title}
              </a>
              <small>
                {formatPercent(candidate.score)}
                {' · '}
                {Object.entries(candidate.matched)
                  .map(([dimension, option]) => `${dimension}: ${option}`)
                  .join(', ') || 'no match'}
                {' · '}
                {candidate.query ?? '(no query)'}
                {candidate.reason && ` · ${candidate.reason}`}
              </small>
            </li>
          ))}
        </ul>
      </section>
      <BeliefTraceView belief={trace.belief} />
    </>
  )
}
