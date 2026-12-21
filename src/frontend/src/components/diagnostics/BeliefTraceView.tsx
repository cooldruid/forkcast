import type { BeliefTrace } from '../../api/diagnostics/BeliefTrace'
import { formatNumber, formatPercent, formatQuery, formatSelections } from '../../diagnostics/format'
import { MassBar } from './MassBar'

interface BeliefTraceViewProps {
  belief: BeliefTrace
}

export function BeliefTraceView({ belief }: BeliefTraceViewProps) {
  return (
    <>
      <section>
        <h3>Belief</h3>
        <dl className="debug-stats">
          <dt>Live hypotheses</dt>
          <dd>{belief.hypothesisCount}</dd>
          <dt>Entropy</dt>
          <dd>{formatNumber(belief.entropy)} bits</dd>
          <dt>Covered mass</dt>
          <dd>{formatPercent(belief.coveredMass)}</dd>
        </dl>
      </section>
      <section>
        <h3>Confident queries (greedy cover)</h3>
        {belief.confidentQueries.map((query) => (
          <MassBar key={query.query} label={formatQuery(query.query)} value={query.mass} />
        ))}
      </section>
      <section>
        <h3>Top queries</h3>
        {belief.topQueries.map((query) => (
          <MassBar key={query.query} label={formatQuery(query.query)} value={query.mass} />
        ))}
      </section>
      <section>
        <h3>Dimensions</h3>
        {belief.marginals.map((dimension) => (
          <details key={dimension.dimension} open>
            <summary>{dimension.dimension}</summary>
            {dimension.options.map((option) => (
              <MassBar key={option.optionId} label={option.optionId} value={option.probability} />
            ))}
          </details>
        ))}
      </section>
      <section>
        <h3>Top hypotheses</h3>
        <table className="debug-table">
          <tbody>
            {belief.topHypotheses.map((hypothesis) => {
              const label = formatSelections(hypothesis.selections)
              return (
                <tr key={label}>
                  <td>{label}</td>
                  <td className="number">{formatPercent(hypothesis.weight)}</td>
                </tr>
              )
            })}
          </tbody>
        </table>
      </section>
    </>
  )
}
