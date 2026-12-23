import { useEffect, useMemo, useRef, useState } from 'react'
import type { AnswerValue } from '../api/AnswerValue'
import type { QuizAnswer } from '../api/QuizAnswer'
import type { QuizStep } from '../api/QuizStep'
import { fetchNextQuestion } from '../api/client'
import { parseIngredients } from '../session/parseIngredients'
import { IngredientFields } from './IngredientFields'
import { LoadingScreen } from './LoadingScreen'
import { MessageScreen } from './MessageScreen'
import { WarmerMeter } from './WarmerMeter'

const ANSWER_BUTTONS: { value: AnswerValue; label: string }[] = [
  { value: 'yes', label: 'Yes' },
  { value: 'no', label: 'No' },
  { value: 'dontKnow', label: "I don't know" },
]

interface QuizScreenProps {
  answers: QuizAnswer[]
  positiveIngredients: string[]
  negativeIngredients: string[]
  seed: number
  paused: boolean
  onAnswer: (questionId: string, value: AnswerValue) => void
  onBack: () => void
  onIngredientsChanged: (positiveIngredients: string[], negativeIngredients: string[]) => void
  onShowMe: (positiveIngredients: string[], negativeIngredients: string[]) => void
  onError: (error: unknown) => void
}

export function QuizScreen({
  answers,
  positiveIngredients,
  negativeIngredients,
  seed,
  paused,
  onAnswer,
  onBack,
  onIngredientsChanged,
  onShowMe,
  onError,
}: QuizScreenProps) {
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<{ request: object; step: QuizStep | null } | null>(null)
  const [shown, setShown] = useState<QuizStep | null>(null)
  const [positive, setPositive] = useState(positiveIngredients.join(', '))
  const [negative, setNegative] = useState(negativeIngredients.join(', '))
  const [ingredientsOpen, setIngredientsOpen] = useState(positiveIngredients.length + negativeIngredients.length > 0)

  const request = useMemo(
    () => ({ evidence: { answers, positiveIngredients, negativeIngredients }, attempt }),
    [answers, positiveIngredients, negativeIngredients, attempt],
  )
  const firstRequest = useRef(request)

  useEffect(() => {
    const controller = new AbortController()
    fetchNextQuestion(request.evidence, seed, controller.signal)
      .then((step) => {
        setLoaded({ request, step })
        setShown(step)
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoaded({ request, step: null })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [request, seed, onError])

  const loading = loaded?.request !== request
  const failed = !loading && loaded.step === null
  const done = !loading && loaded.step !== null && loaded.step.question === null

  useEffect(() => {
    if (!paused && done && loaded.request !== firstRequest.current) {
      onShowMe(positiveIngredients, negativeIngredients)
    }
  })

  function commitIngredients() {
    const nextPositive = parseIngredients(positive)
    const nextNegative = parseIngredients(negative)
    if (!sameItems(nextPositive, positiveIngredients) || !sameItems(nextNegative, negativeIngredients)) {
      onIngredientsChanged(nextPositive, nextNegative)
    }
  }

  function showMe() {
    onShowMe(parseIngredients(positive), parseIngredients(negative))
  }

  const retry = () => setAttempt(attempt + 1)

  if (!shown) {
    return failed ? (
      <MessageScreen title="No questions yet" text="The questions could not be loaded.">
        <button type="button" className="primary" onClick={retry}>
          Try again
        </button>
        <button type="button" className="secondary" onClick={showMe}>
          Just show me
        </button>
      </MessageScreen>
    ) : (
      <LoadingScreen text="Loading…" />
    )
  }

  const question = shown.question

  return (
    <div className="quiz">
      <WarmerMeter progress={shown.progress} />
      {failed ? (
        <div className="question-card" role="status">
          <p>The next question could not be loaded.</p>
          <button type="button" className="primary" onClick={retry}>
            Try again
          </button>
        </div>
      ) : question ? (
        <div className="question-card">
          <h1 aria-live="polite">{question.text}</h1>
          <div className="answer-buttons">
            {ANSWER_BUTTONS.map(({ value, label }) => (
              <button
                key={value}
                type="button"
                className={value === 'dontKnow' ? 'secondary' : 'primary'}
                disabled={loading}
                onClick={() => onAnswer(question.id, value)}
              >
                {label}
              </button>
            ))}
          </div>
        </div>
      ) : (
        <div className="question-card">
          <h1>That's enough to go on</h1>
          <button type="button" className="primary" onClick={showMe}>
            Show me recipes
          </button>
        </div>
      )}
      <div className="actions">
        {answers.length > 0 && (
          <button type="button" className="secondary" onClick={onBack}>
            Back
          </button>
        )}
        <button type="button" className="secondary" onClick={showMe}>
          Just show me
        </button>
      </div>
      <button
        type="button"
        className="link-button ingredients-toggle"
        aria-expanded={ingredientsOpen}
        onClick={() => setIngredientsOpen(!ingredientsOpen)}
      >
        Ingredients in mind?
      </button>
      {ingredientsOpen && (
        <IngredientFields
          positive={positive}
          negative={negative}
          onPositiveChange={setPositive}
          onNegativeChange={setNegative}
          onCommit={commitIngredients}
        />
      )}
    </div>
  )
}

function sameItems(left: string[], right: string[]): boolean {
  return left.length === right.length && left.every((item, index) => item === right[index])
}
