import type { useMealie } from '../mealie/useMealie'
import type { Session } from '../session/Session'
import { AddToMealieButton } from './AddToMealieButton'
import { Icon } from './Icon'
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

  const moreButton = (
    <button type="button" className="primary" onClick={onMore}>
      {exhausted ? 'Try again' : 'More like this'}
    </button>
  )

  const startOverButton = (
    <button type="button" className="secondary" onClick={onStartOver}>
      Start over
    </button>
  )

  if (liked.length === 0) {
    const actions = (
      <>
        {moreButton}
        {startOverButton}
      </>
    )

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
      <div className="results-content">
        <h1>Your picks</h1>
        {exhausted && <p role="status">No more new recipes for these answers.</p>}
        <ul>
          {liked.map((card) => (
            <li key={card.url}>
              <a
                className="result-photo"
                href={card.url}
                target="_blank"
                rel="noopener noreferrer"
                tabIndex={-1}
                aria-hidden="true"
              >
                <RecipeImage url={card.imageUrl} />
              </a>
              <div className="result-text">
                <strong>{card.title}</strong>
                <RecipeDetails card={card} />
                <div className="result-buttons">
                  <a
                    className="button dark"
                    href={card.url}
                    target="_blank"
                    rel="noopener noreferrer"
                    aria-label={`Open ${card.title}`}
                  >
                    Open <Icon name="external" />
                  </a>
                  {mealie.connected && (
                    <AddToMealieButton status={mealie.statuses[card.url]} onAdd={() => void mealie.add(card.url)} />
                  )}
                </div>
              </div>
            </li>
          ))}
        </ul>
      </div>
      <div className="bar">
        <div className="bar-actions">
          {startOverButton}
          {moreButton}
        </div>
      </div>
    </div>
  )
}
