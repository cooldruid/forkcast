import { useState } from 'react'
import type { QuizTrace } from '../../api/diagnostics/QuizTrace'
import { formatNumber, formatPercent } from '../../diagnostics/format'
import { BeliefTraceView } from './BeliefTraceView'

const COLLAPSED_QUESTIONS = 8

const QUESTION_KINDS: Record<NonNullable<QuizTrace['questionKind']>, string> = {
  trait: 'Choosing a trait question, by expected entropy drop across unsettled dimensions',
  option: 'Choosing an option or group question, by probability (a group: average of its options)',
  alwaysAsk: 'Choosing an always-ask question, by probability',
  tiles: 'Showing the options of the group just answered yes',
}

const STOP_REASONS: Record<NonNullable<QuizTrace['stopReason']>, string> = {
  maxQuestions: 'Stopped: question limit reached',
  settled: 'Stopped: every dimension is settled',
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
          <dt>Trait answers</dt>
          <dd>
            {trace.traitCount} / {trace.maxTraitQuestions}
          </dd>
          <dt>Questions after a yes</dt>
          <dd>{trace.questionsAfterYes}</dd>
          <dt>Min gain</dt>
          <dd>{formatNumber(trace.minGain)} bits</dd>
        </dl>
      </section>
      <section>
        <h3>Candidate questions</h3>
        {trace.questionKind && (
          <p className="debug-status">
            {QUESTION_KINDS[trace.questionKind]}
            {trace.dimension && ` for ${trace.dimension}`}
          </p>
        )}
        <table className="debug-table">
          <thead>
            <tr>
              <th>Question</th>
              <th className="number" title={trace.questionKind === 'trait' ? 'Expected entropy drop (bits)' : 'Probability'}>
                {trace.questionKind === 'trait' ? 'Gain' : 'Prob.'}
              </th>
            </tr>
          </thead>
          <tbody>
            {questions.map((question) => (
              <tr
                key={question.id}
                className={question.isChosen ? 'chosen' : question.isEligible ? undefined : 'ineligible'}
              >
                <td title={question.text}>
                  {question.id}
                  {question.isInPool && !question.isChosen && <span className="debug-tag">pool</span>}
                </td>
                <td className="number">
                  {trace.questionKind === 'trait' ? formatNumber(question.score) : formatPercent(question.score)}
                </td>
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
