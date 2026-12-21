import { useState } from 'react'
import type { QuizTrace } from '../../api/diagnostics/QuizTrace'
import { formatNumber, formatPercent } from '../../diagnostics/format'
import { BeliefTraceView } from './BeliefTraceView'

const COLLAPSED_QUESTIONS = 8

const STOP_REASONS: Record<NonNullable<QuizTrace['stopReason']>, string> = {
  maxQuestions: 'Stopped: question limit reached',
  confident: 'Stopped: confident queries cover the stop mass',
  noInformativeQuestion: 'Stopped: no question reaches the minimum gain',
}

interface QuizTraceViewProps {
  trace: QuizTrace
}

export function QuizTraceView({ trace }: QuizTraceViewProps) {
  const [showAll, setShowAll] = useState(false)
  const questions = showAll ? trace.questions : trace.questions.slice(0, COLLAPSED_QUESTIONS)

  return (
    <>
      <section>
        <p className="debug-status">{trace.stopReason ? STOP_REASONS[trace.stopReason] : 'Asking'}</p>
        <dl className="debug-stats">
          <dt>Answers</dt>
          <dd>
            {trace.answerCount} / {trace.maxQuestions}
          </dd>
          <dt>Covered / stop mass</dt>
          <dd>
            {formatPercent(trace.belief.coveredMass)} / {formatPercent(trace.stopMass)}
          </dd>
          <dt>Min gain</dt>
          <dd>{formatNumber(trace.minGain)} bits</dd>
        </dl>
      </section>
      <section>
        <h3>Candidate questions</h3>
        <table className="debug-table">
          <thead>
            <tr>
              <th>Question</th>
              <th className="number" title="Expected confidence gain">Conf.</th>
              <th className="number" title="Expected information gain (bits)">Info</th>
              <th className="number">Effort</th>
              <th className="number" title="Confidence gain / effort">Score</th>
            </tr>
          </thead>
          <tbody>
            {questions.map((question, index) => (
              <tr
                key={question.id}
                className={
                  index === 0 && !trace.stopReason ? 'chosen' : question.isEligible ? undefined : 'ineligible'
                }
              >
                <td title={question.text}>{question.id}</td>
                <td className="number">{formatNumber(question.confidenceGain)}</td>
                <td className="number">{formatNumber(question.informationGain)}</td>
                <td className="number">{question.effort}</td>
                <td className="number">{formatNumber(question.score)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        {trace.questions.length > COLLAPSED_QUESTIONS && (
          <button type="button" className="link-button" onClick={() => setShowAll(!showAll)}>
            {showAll ? 'Show fewer' : `Show all ${trace.questions.length}`}
          </button>
        )}
      </section>
      <BeliefTraceView belief={trace.belief} />
    </>
  )
}
