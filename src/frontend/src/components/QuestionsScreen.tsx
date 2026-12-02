import { useEffect, useState } from 'react'
import type { FormEvent } from 'react'
import type { Answers } from '../api/Answers'
import type { Question } from '../api/Question'
import { fetchQuestions } from '../api/client'
import { parseIngredients } from '../session/parseIngredients'
import { LoadingScreen } from './LoadingScreen'
import { MessageScreen } from './MessageScreen'
import { QuestionField } from './QuestionField'

interface QuestionsScreenProps {
  initialAnswers: Answers
  onSubmit: (answers: Answers) => void
  onError: (error: unknown) => void
}

export function QuestionsScreen({ initialAnswers, onSubmit, onError }: QuestionsScreenProps) {
  const [questions, setQuestions] = useState<Question[] | null>(null)
  const [failed, setFailed] = useState(false)
  const [attempt, setAttempt] = useState(0)
  const [selections, setSelections] = useState(initialAnswers.selections)
  const [positive, setPositive] = useState(initialAnswers.positiveIngredients.join(', '))
  const [negative, setNegative] = useState(initialAnswers.negativeIngredients.join(', '))

  useEffect(() => {
    const controller = new AbortController()
    fetchQuestions(controller.signal)
      .then(setQuestions)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setFailed(true)
          onError(error)
        }
      })
    return () => controller.abort()
  }, [attempt, onError])

  function retry() {
    setFailed(false)
    setAttempt(attempt + 1)
  }

  function select(questionId: string, optionId: string | null) {
    const { [questionId]: _, ...others } = selections
    setSelections(optionId === null ? others : { ...others, [questionId]: optionId })
  }

  function submit(event: FormEvent) {
    event.preventDefault()
    onSubmit({
      selections,
      positiveIngredients: parseIngredients(positive),
      negativeIngredients: parseIngredients(negative),
    })
  }

  if (failed) {
    return (
      <MessageScreen title="No questions yet" text="The questions could not be loaded.">
        <button type="button" className="primary" onClick={retry}>
          Try again
        </button>
      </MessageScreen>
    )
  }

  if (!questions) {
    return <LoadingScreen text="Loading…" />
  }

  return (
    <form className="questions" onSubmit={submit}>
      <h1>What do you feel like eating?</h1>
      {questions.map((question) => (
        <QuestionField
          key={question.id}
          question={question}
          selected={selections[question.id] ?? null}
          onSelect={(optionId) => select(question.id, optionId)}
        />
      ))}
      <label className="text-field">
        <span>Ingredients you want (optional)</span>
        <input
          value={positive}
          onChange={(event) => setPositive(event.target.value)}
          placeholder="spinach, coconut milk"
          autoComplete="off"
        />
      </label>
      <label className="text-field">
        <span>Ingredients you'd rather skip (optional)</span>
        <input
          value={negative}
          onChange={(event) => setNegative(event.target.value)}
          placeholder="onion, celery"
          autoComplete="off"
        />
        <small>A preference only. Always check the recipe if you have an allergy.</small>
      </label>
      <button type="submit" className="primary">
        Find recipes
      </button>
    </form>
  )
}
