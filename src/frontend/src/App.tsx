import { useEffect } from 'react'
import { MotionConfig } from 'motion/react'
import { LoadingScreen } from './components/LoadingScreen'
import { QuestionsScreen } from './components/QuestionsScreen'
import { ResultsScreen } from './components/ResultsScreen'
import { Snackbar } from './components/Snackbar'
import { SwipeScreen } from './components/SwipeScreen'
import { useSession } from './session/useSession'

export default function App() {
  const { session, submit, fetchMore, swipe, startOver, raiseError, dismissError } = useSession()

  useEffect(() => {
    window.scrollTo(0, 0)
  }, [session.phase])

  return (
    <MotionConfig reducedMotion="user">
      <header className="app-header">
        <span className="brand">Forkcast</span>
        {session.phase !== 'questions' && (
          <button type="button" className="link-button" onClick={startOver}>
            Start over
          </button>
        )}
      </header>
      <main>
        {session.phase === 'questions' && (
          <QuestionsScreen initialAnswers={session.answers} onSubmit={submit} onError={raiseError} />
        )}
        {session.phase === 'fetching' && <LoadingScreen text="Finding recipes…" />}
        {session.phase === 'swiping' && (
          <SwipeScreen
            cards={session.cards}
            position={session.position}
            randomPicks={session.randomPicks}
            onSwipe={swipe}
          />
        )}
        {session.phase === 'results' && (
          <ResultsScreen session={session} onMore={fetchMore} onStartOver={startOver} />
        )}
      </main>
      {session.error && <Snackbar message={session.error} onDismiss={dismissError} />}
    </MotionConfig>
  )
}
