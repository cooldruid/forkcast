import type { Session } from './Session'
import type { SessionAction } from './SessionAction'

export function createSession(seed: number): Session {
  return {
    phase: 'quiz',
    answers: [],
    positiveIngredients: [],
    negativeIngredients: [],
    feedback: [],
    seed,
    round: 0,
    seenUrls: [],
    cards: [],
    position: 0,
    liked: [],
    error: null,
  }
}

export function sessionReducer(session: Session, action: SessionAction): Session {
  switch (action.type) {
    case 'answer':
      return { ...session, answers: [...session.answers, action.answer] }

    case 'back':
      return { ...session, answers: session.answers.slice(0, -1) }

    case 'ingredientsChanged':
      return {
        ...session,
        positiveIngredients: action.positiveIngredients,
        negativeIngredients: action.negativeIngredients,
      }

    case 'showMe':
      return {
        ...session,
        phase: 'fetching',
        positiveIngredients: action.positiveIngredients,
        negativeIngredients: action.negativeIngredients,
        error: null,
      }

    case 'fetchMore':
      return { ...session, phase: 'fetching', error: null }

    case 'batchLoaded': {
      const { cards } = action.batch
      return {
        ...session,
        phase: cards.length > 0 ? 'swiping' : 'results',
        round: session.round + 1,
        seenUrls: [...session.seenUrls, ...cards.map((card) => card.url)],
        cards,
        position: 0,
      }
    }

    case 'batchFailed':
      return {
        ...session,
        phase: session.seenUrls.length > 0 ? 'results' : 'quiz',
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
        feedback: [...session.feedback, { selections: card.selections, liked: action.liked }],
      }
    }

    case 'startOver':
      return createSession(action.seed)
  }
}
