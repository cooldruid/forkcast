import type { Session } from './Session'
import type { SessionAction } from './SessionAction'

export function createSession(seed: number): Session {
  return {
    phase: 'quiz',
    fetchingFrom: 'quiz',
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

function undoSwipe(session: Session): Session {
  const wasLiked = session.feedback.at(-1)?.liked
  return {
    ...session,
    phase: 'swiping',
    position: session.position - 1,
    liked: wasLiked ? session.liked.slice(0, -1) : session.liked,
    feedback: session.feedback.slice(0, -1),
    seenUrls: session.seenUrls.slice(0, -1),
  }
}

function returnToQuiz(session: Session): Session {
  return {
    ...session,
    phase: 'quiz',
    round: session.cards.length > 0 ? session.round - 1 : session.round,
    cards: [],
    position: 0,
  }
}

export function sessionReducer(session: Session, action: SessionAction): Session {
  switch (action.type) {
    case 'answer':
      return { ...session, answers: [...session.answers, action.answer] }

    case 'back':
      switch (session.phase) {
        case 'quiz':
          return { ...session, answers: session.answers.slice(0, -1) }
        case 'fetching':
          return { ...session, phase: session.fetchingFrom }
        case 'swiping':
          return session.position > 0 ? undoSwipe(session) : returnToQuiz(session)
        case 'results':
          if (session.cards.length === 0) {
            return returnToQuiz(session)
          }
          return session.position < session.cards.length ? { ...session, phase: 'swiping' } : undoSwipe(session)
      }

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
        fetchingFrom: 'quiz',
        answers: action.tilesAnswer ? [...session.answers, action.tilesAnswer] : session.answers,
        positiveIngredients: action.positiveIngredients,
        negativeIngredients: action.negativeIngredients,
        error: null,
      }

    case 'fetchMore':
      return { ...session, phase: 'fetching', fetchingFrom: 'results', error: null }

    case 'batchLoaded': {
      const { cards } = action.batch
      return {
        ...session,
        phase: cards.length > 0 ? 'swiping' : 'results',
        round: session.round + 1,
        cards,
        position: 0,
      }
    }

    case 'batchFailed':
      return { ...session, phase: session.fetchingFrom, error: action.message }

    case 'errorRaised':
      return { ...session, error: action.message }

    case 'errorDismissed':
      return { ...session, error: null }

    case 'swipe': {
      const card = session.cards[session.position]
      if (session.phase !== 'swiping' || card?.url !== action.url) {
        return session
      }
      const position = session.position + 1
      return {
        ...session,
        phase: position < session.cards.length ? 'swiping' : 'results',
        position,
        liked: action.liked ? [...session.liked, card] : session.liked,
        feedback: [...session.feedback, { selections: card.selections, liked: action.liked }],
        seenUrls: [...session.seenUrls, card.url],
      }
    }

    case 'seePicks':
      return session.phase === 'swiping' && session.liked.length > 0 ? { ...session, phase: 'results' } : session

    case 'startOver':
      return createSession(action.seed)
  }
}
