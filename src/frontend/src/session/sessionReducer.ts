import type { Answers } from '../api/Answers'
import type { RandomPick } from '../api/RandomPick'
import type { Session } from './Session'
import type { SessionAction } from './SessionAction'

export const initialSession: Session = {
  phase: 'questions',
  answers: { selections: {}, positiveIngredients: [], negativeIngredients: [] },
  randomPicks: [],
  seenUrls: [],
  cards: [],
  position: 0,
  liked: [],
  error: null,
}

export function sessionReducer(session: Session, action: SessionAction): Session {
  switch (action.type) {
    case 'submit':
      return { ...initialSession, phase: 'fetching', answers: action.answers }

    case 'fetchMore':
      return { ...session, phase: 'fetching', error: null }

    case 'batchLoaded': {
      const { cards, randomPicks } = action.batch
      return {
        ...session,
        phase: cards.length > 0 ? 'swiping' : 'results',
        answers: applyPicks(session.answers, randomPicks),
        randomPicks: randomPicks.length > 0 ? randomPicks : session.randomPicks,
        seenUrls: [...session.seenUrls, ...cards.map((card) => card.url)],
        cards,
        position: 0,
      }
    }

    case 'batchFailed':
      return {
        ...session,
        phase: session.seenUrls.length > 0 ? 'results' : 'questions',
        error: action.message,
      }

    case 'errorRaised':
      return { ...session, error: action.message }

    case 'errorDismissed':
      return { ...session, error: null }

    case 'swipe': {
      const card = session.cards[session.position]
      if (session.phase !== 'swiping' || !card) {
        return session
      }
      const position = session.position + 1
      return {
        ...session,
        phase: position < session.cards.length ? 'swiping' : 'results',
        position,
        liked: action.liked ? [...session.liked, card] : session.liked,
      }
    }

    case 'startOver':
      return initialSession
  }
}

function applyPicks(answers: Answers, picks: RandomPick[]): Answers {
  return {
    ...answers,
    selections: {
      ...answers.selections,
      ...Object.fromEntries(picks.map((pick) => [pick.questionId, pick.optionId])),
    },
  }
}
