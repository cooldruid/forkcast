import { useLayoutEffect, useMemo, useRef, useState } from 'react'
import { animate, motion, motionValue, useReducedMotion, useTransform } from 'motion/react'
import type { AnimationPlaybackControls, PanInfo } from 'motion/react'
import type { Card } from '../api/Card'
import { RecipeDetails } from './RecipeDetails'
import { RecipeImage } from './RecipeImage'
import { useArrowKeys } from './useArrowKeys'

const SWIPE_DISTANCE = 100
const SWIPE_VELOCITY = 500

interface SwipeCardProps {
  card: Card
  next: Card | undefined
  paused: boolean
  onSwipe: (url: string, liked: boolean) => void
}

export function SwipeCard({ card, next, paused, onSwipe }: SwipeCardProps) {
  const [turn, setTurn] = useState(0)
  const plate = useMemo(() => ({ key: `${turn}:${card.url}`, url: card.url, x: motionValue(0) }), [turn, card.url])
  const { x } = plate
  const rotate = useTransform(x, [-300, 300], [-15, 15])
  const likeOpacity = useTransform(x, [20, SWIPE_DISTANCE], [0, 1])
  const skipOpacity = useTransform(x, [-SWIPE_DISTANCE, -20], [1, 0])
  const reducedMotion = useReducedMotion()
  const flight = useRef<AnimationPlaybackControls | null>(null)

  useLayoutEffect(() => {
    const unsubscribe = x.on('animationCancel', () => {
      flight.current = null
    })
    return () => {
      unsubscribe()
      flight.current?.stop()
      flight.current = null
    }
  }, [x])

  async function leave(liked: boolean) {
    if (flight.current) {
      return
    }
    const distance = window.innerWidth
    const animation = animate(x, liked ? distance : -distance, { duration: reducedMotion ? 0 : 0.25 })
    flight.current = animation
    await animation
    if (flight.current === animation) {
      onSwipe(plate.url, liked)
      setTurn((current) => current + 1)
    }
  }

  function handleDragEnd(_: unknown, { offset, velocity }: PanInfo) {
    const flicked = Math.abs(velocity.x) > SWIPE_VELOCITY && velocity.x * offset.x > 0
    if (Math.abs(offset.x) > SWIPE_DISTANCE || flicked) {
      void leave(offset.x > 0)
    }
  }

  useArrowKeys(!paused, () => void leave(false), () => void leave(true))

  return (
    <>
      <div className="plate-area">
        {next && (
          <div key={next.url} className="next-plate" aria-hidden="true">
            <RecipeImage url={next.imageUrl} />
          </div>
        )}
        <motion.div
          key={plate.key}
          className="plate"
          style={{ x, rotate }}
          drag="x"
          dragSnapToOrigin
          dragMomentum={false}
          onDragEnd={handleDragEnd}
        >
          <RecipeImage url={card.imageUrl} />
          <motion.span className="stamp skip" style={{ opacity: skipOpacity }} aria-hidden="true">
            Skip
          </motion.span>
          <motion.span className="stamp like" style={{ opacity: likeOpacity }} aria-hidden="true">
            Like
          </motion.span>
        </motion.div>
      </div>
      <div className="recipe-title" aria-live="polite">
        <h1>{card.title}</h1>
        <RecipeDetails card={card} />
      </div>
      <div className="answers">
        <div className="answer-pair">
          <button type="button" className="paper big" onClick={() => void leave(false)}>
            <span className="key-hint" aria-hidden="true">
              ←
            </span>
            Skip
          </button>
          <button type="button" className="primary big" onClick={() => void leave(true)}>
            Like
            <span className="key-hint" aria-hidden="true">
              →
            </span>
          </button>
        </div>
      </div>
    </>
  )
}
