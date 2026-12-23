import type { useMealie } from '../mealie/useMealie'
import type { Session } from '../session/Session'
import { AddToMealieButton } from './AddToMealieButton'
import { MessageScreen } from './MessageScreen'
import { RecipeDetails } from './RecipeDetails'
import { RecipeImage } from './RecipeImage'

interface ResultsScreenProps {
  session: Session
  mealie: Pick<ReturnType<typeof useMealie>, 'connected' | 'statuses' | 'add'>
  onMore: () => void
  onStartOver: () => void
}

export function ResultsScreen({ session, mealie, onMore, onStartOver }: ResultsScreenProps) {
  const { cards, liked, seenUrls } = session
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
            {mealie.connected && (
              <AddToMealieButton status={mealie.statuses[card.url]} onAdd={() => void mealie.add(card.url)} />
            )}
          </li>
        ))}
      </ul>
      <div className="actions">{actions}</div>
    </div>
  )
}
