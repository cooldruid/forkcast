import { useEffect, useId, useMemo, useState } from 'react'
import type { AnswerValue } from '../api/AnswerValue'
import type { QuizAnswer } from '../api/QuizAnswer'
import type { QuizStep } from '../api/QuizStep'
import { fetchNextQuestion } from '../api/client'
import { LoginRequiredError } from '../errors/LoginRequiredError'
import { getIngredientsLabel } from '../session/getIngredientsLabel'
import { getPicks } from '../session/getPicks'
import { parseIngredients } from '../session/parseIngredients'
import { ForkMeter } from './ForkMeter'
import { Icon } from './Icon'
import { IngredientsPanel } from './IngredientsPanel'
import { LoadingScreen } from './LoadingScreen'
import { MessageScreen } from './MessageScreen'
import { OptionTiles } from './OptionTiles'
import { useArrowKeys } from './useArrowKeys'

const LONG_QUESTION = 24

interface QuizScreenProps {
  answers: QuizAnswer[]
  positiveIngredients: string[]
  negativeIngredients: string[]
  seed: number
  diet: string | null | undefined
  paused: boolean
  logins: number
  ingredientsOpen: boolean
  onIngredientsOpenChange: (open: boolean) => void
  onAnswer: (questionId: string, value: AnswerValue, picks?: string[]) => void
  onIngredientsChanged: (positiveIngredients: string[], negativeIngredients: string[]) => void
  onShowMe: (positiveIngredients: string[], negativeIngredients: string[], tilesAnswer?: QuizAnswer) => void
  onError: (error: unknown) => void
}

export function QuizScreen({
  answers,
  positiveIngredients,
  negativeIngredients,
  seed,
  diet,
  paused,
  logins,
  ingredientsOpen,
  onIngredientsOpenChange,
  onAnswer,
  onIngredientsChanged,
  onShowMe,
  onError,
}: QuizScreenProps) {
  const [attempt, setAttempt] = useState(0)
  const [loaded, setLoaded] = useState<{ request: object; step: QuizStep | null; needsLogin?: boolean } | null>(null)
  const [seenLogins, setSeenLogins] = useState(logins)
  if (seenLogins !== logins) {
    setSeenLogins(logins)
    if (loaded?.needsLogin) {
      setAttempt(attempt + 1)
    }
  }
  const [shown, setShown] = useState<QuizStep | null>(null)
  const [positive, setPositive] = useState(positiveIngredients.join(', '))
  const [negative, setNegative] = useState(negativeIngredients.join(', '))

  const evidence = useMemo(
    () => ({ answers, positiveIngredients, negativeIngredients }),
    [answers, positiveIngredients, negativeIngredients],
  )
  const request = useMemo(() => ({ evidence, attempt, diet }), [evidence, attempt, diet])
  const [reviewed, setReviewed] = useState({ evidence, diet })
  if (reviewed.diet !== diet) {
    setReviewed({ evidence, diet })
  }

  useEffect(() => {
    const controller = new AbortController()
    fetchNextQuestion(request.evidence, seed, controller.signal)
      .then((step) => {
        setLoaded({ request, step })
        setShown(step)
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoaded({ request, step: null, needsLogin: error instanceof LoginRequiredError })
          onError(error)
        }
      })
    return () => controller.abort()
  }, [request, seed, onError])

  const loading = loaded?.request !== request
  const failed = !loading && loaded.step === null
  const done = !loading && loaded.step !== null && loaded.step.question === null

  const question = shown?.question ?? null
  const options = failed ? undefined : question?.options
  const [tapped, setTapped] = useState<{ questionId?: string; ids: string[] }>({ ids: [] })
  if (tapped.questionId !== question?.id) {
    setTapped({ questionId: question?.id, ids: [] })
  }
  const picks = getPicks(options ?? [], tapped.ids)
  const titleId = useId()

  useArrowKeys(
    !paused && !loading && !failed && question !== null,
    () => (options ? answerNone() : answerWith('no')),
    () => (options ? answerDone() : answerWith('yes')),
  )

  useEffect(() => {
    if (!paused && done && evidence !== reviewed.evidence) {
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

  function answerWith(value: AnswerValue, picks?: string[]) {
    if (question) {
      onAnswer(question.id, value, picks)
    }
  }

  function answerNone() {
    if (picks.length === 0) {
      answerWith('no')
    }
  }

  function answerDone() {
    if (picks.length > 0) {
      answerWith('yes', picks)
    }
  }

  function toggle(id: string) {
    setTapped(({ questionId, ids }) => ({
      questionId,
      ids: ids.includes(id) ? ids.filter((other) => other !== id) : [...ids, id],
    }))
  }

  function openIngredients(tab: HTMLButtonElement) {
    tab.focus({ preventScroll: true })
    onIngredientsOpenChange(true)
  }

  function closeIngredients() {
    commitIngredients()
    onIngredientsOpenChange(false)
  }

  function showMe() {
    const tilesAnswer: QuizAnswer | undefined =
      !loading && question && picks.length > 0
        ? { questionId: question.id, value: 'yes', picks }
        : undefined
    onShowMe(parseIngredients(positive), parseIngredients(negative), tilesAnswer)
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

  const ingredientCount = positiveIngredients.length + negativeIngredients.length
  const title = failed ? 'The next question could not be loaded.' : (question?.text ?? "That's enough to go on")

  return (
    <div className={options ? 'quiz picking' : 'quiz'}>
      <div className="quiz-meter">
        <div className="top-row">
          <button type="button" className="text-button" onClick={showMe}>
            Skip to results <Icon name="arrowRight" />
          </button>
        </div>
        <ForkMeter progress={shown.progress} />
      </div>
      <div className="quiz-question">
        <div aria-live="polite">
          <h1 id={titleId} className={title.length > LONG_QUESTION ? 'long' : undefined}>
            {title}
          </h1>
        </div>
        {options && (
          <OptionTiles
            options={options}
            tappedIds={tapped.ids}
            labelledBy={titleId}
            disabled={loading}
            onToggle={toggle}
          />
        )}
      </div>
      <div className="answers">
        {failed ? (
          <button type="button" className="primary big" onClick={retry}>
            Try again
          </button>
        ) : options ? (
          <>
            <div className="answer-pair">
              <button
                type="button"
                className="paper big"
                disabled={loading || picks.length > 0}
                onClick={answerNone}
              >
                None
              </button>
              <button
                type="button"
                className="primary big"
                disabled={loading || picks.length === 0}
                onClick={answerDone}
              >
                Done
              </button>
            </div>
            <button
              type="button"
              className="secondary"
              disabled={loading || picks.length > 0}
              onClick={() => answerWith('yes')}
            >
              Any of these
            </button>
          </>
        ) : question ? (
          <>
            <div className="answer-pair">
              <button type="button" className="paper big" disabled={loading} onClick={() => answerWith('no')}>
                No
              </button>
              <button type="button" className="primary big" disabled={loading} onClick={() => answerWith('yes')}>
                Yes
              </button>
            </div>
            <button type="button" className="secondary" disabled={loading} onClick={() => answerWith('dontKnow')}>
              I don't know
            </button>
          </>
        ) : (
          <button type="button" className="primary big" onClick={showMe}>
            Show me recipes
          </button>
        )}
      </div>
      <button
        type="button"
        className="ingredients-tab"
        aria-haspopup="dialog"
        onClick={(event) => openIngredients(event.currentTarget)}
      >
        <span>{getIngredientsLabel(ingredientCount)}</span>
        <span className="ingredients-tab-icon">
          <Icon name={ingredientCount > 0 ? 'pencil' : 'plus'} />
        </span>
      </button>
      {ingredientsOpen && (
        <IngredientsPanel
          positive={positive}
          negative={negative}
          onPositiveChange={setPositive}
          onNegativeChange={setNegative}
          onClose={closeIngredients}
        />
      )}
    </div>
  )
}

function sameItems(left: string[], right: string[]): boolean {
  return left.length === right.length && left.every((item, index) => item === right[index])
}
