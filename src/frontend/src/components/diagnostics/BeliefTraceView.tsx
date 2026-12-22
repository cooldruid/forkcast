import type { BeliefTrace } from '../../api/diagnostics/BeliefTrace'
import { formatPercent } from '../../diagnostics/format'
import { MassBar } from './MassBar'

interface BeliefTraceViewProps {
  belief: BeliefTrace
}

export function BeliefTraceView({ belief }: BeliefTraceViewProps) {
  return (
    <section>
      <h3>Dimensions</h3>
      {belief.marginals.map((dimension) => (
        <details key={dimension.dimension} open>
          <summary>
            {dimension.dimension} ·{' '}
            {dimension.isRelevance
              ? `shortlist ${formatPercent(dimension.shortlistMass)} · ${dimension.isSettled ? 'settled' : 'unsettled'} · ${dimension.questionsAsked} asked`
              : dimension.questionsAsked > 0
                ? 'asked'
                : 'not asked'}
          </summary>
          {dimension.options.map((option) => (
            <MassBar key={option.optionId} label={option.optionId} value={option.probability} />
          ))}
        </details>
      ))}
    </section>
  )
}
