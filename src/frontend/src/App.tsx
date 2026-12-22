import { useEffect } from 'react'
import { MotionConfig } from 'motion/react'
import { DebugPanel } from './components/diagnostics/DebugPanel'
import { LoadingScreen } from './components/LoadingScreen'
import { QuizScreen } from './components/QuizScreen'
import { ResultsScreen } from './components/ResultsScreen'
import { Snackbar } from './components/Snackbar'
import { SwipeScreen } from './components/SwipeScreen'
import { useSession } from './session/useSession'

export default function App() {
  const {
    session,
    answer,
    back,
    changeIngredients,
    showMe,
    fetchMore,
    swipe,
    startOver,
    raiseError,
    dismissError,
  } = useSession()

  useEffect(() => {
    window.scrollTo(0, 0)
  }, [session.phase])

  return (
    <MotionConfig reducedMotion="user">
      <header className="app-header">
        <span className="brand">Forkcast</span>
        {(session.phase !== 'quiz' || session.answers.length > 0) && (
          <button type="button" className="link-button" onClick={startOver}>
            Start over
          </button>
        )}
      </header>
      <main>
        {session.phase === 'quiz' && (
          <QuizScreen
            key={session.seed}
            answers={session.answers}
            positiveIngredients={session.positiveIngredients}
            negativeIngredients={session.negativeIngredients}
            seed={session.seed}
            onAnswer={answer}
            onBack={back}
            onIngredientsChanged={changeIngredients}
            onShowMe={showMe}
            onError={raiseError}
          />
        )}
        {session.phase === 'fetching' && <LoadingScreen text="Finding recipes…" />}
        {session.phase === 'swiping' && (
          <SwipeScreen cards={session.cards} position={session.position} onSwipe={swipe} />
        )}
        {session.phase === 'results' && (
          <ResultsScreen session={session} onMore={fetchMore} onStartOver={startOver} />
        )}
      </main>
      {session.error && <Snackbar message={session.error} onDismiss={dismissError} />}
      <DebugPanel />
    </MotionConfig>
  )
}
