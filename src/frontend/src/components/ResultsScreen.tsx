import type { Session } from '../session/Session'
import { MessageScreen } from './MessageScreen'
import { RandomPicksNote } from './RandomPicksNote'
import { RecipeDetails } from './RecipeDetails'
import { RecipeImage } from './RecipeImage'

interface ResultsScreenProps {
  session: Session
  onMore: () => void
  onStartOver: () => void
}

export function ResultsScreen({ session, onMore, onStartOver }: ResultsScreenProps) {
  const { cards, liked, seenUrls, randomPicks } = session
  const exhausted = cards.length === 0

  const actions = (
    <>
      <button type="button" className="primary" onClick={onMore}>
        {exhausted ? 'Try again' : 'More like this'}
      </button>
      <button type="button" className="secondary" onClick={onStartOver}>
        Start over
      </button>
    </>
  )

  if (liked.length === 0) {
    return exhausted ? (
      <MessageScreen
        title={seenUrls.length > 0 ? "That's everything we found" : 'No recipes found'}
        text="Different answers may turn up more."
      >
        {actions}
      </MessageScreen>
    ) : (
      <MessageScreen title="Nothing you liked?" text="We can look for more, or you can change your answers.">
        {actions}
      </MessageScreen>
    )
  }

  return (
    <div className="results">
      <h1>Your picks</h1>
      <RandomPicksNote picks={randomPicks} />
      {exhausted && <p role="status">No more new recipes for these answers.</p>}
      <ul>
        {liked.map((card) => (
          <li key={card.url}>
            <a href={card.url} target="_blank" rel="noopener noreferrer">
              <RecipeImage url={card.imageUrl} />
              <span className="result-text">
                <strong>{card.title}</strong>
                <RecipeDetails card={card} />
              </span>
            </a>
          </li>
        ))}
      </ul>
      <div className="actions">{actions}</div>
    </div>
  )
}
