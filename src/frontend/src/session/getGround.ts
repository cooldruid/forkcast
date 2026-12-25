import type { Ground } from './Ground'
import type { Session } from './Session'

const QUIZ_GROUNDS: Ground[] = ['peach', 'coral', 'yellow', 'pink', 'blue']

export function getGround(session: Session): Ground {
  switch (session.phase) {
    case 'quiz':
      return QUIZ_GROUNDS[session.answers.length % QUIZ_GROUNDS.length]
    case 'fetching':
    case 'swiping':
      return 'pink'
    case 'results':
      return session.liked.length > 0 ? 'yellow' : 'peach'
  }
}
