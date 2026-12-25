import { useEffect, useRef } from 'react'
import { animate, motion, useMotionValue, useReducedMotion, useTransform } from 'motion/react'
import type { PanInfo } from 'motion/react'
import type { Card } from '../api/Card'
import { RecipeDetails } from './RecipeDetails'
import { RecipeImage } from './RecipeImage'

const SWIPE_DISTANCE = 100
const SWIPE_VELOCITY = 500

interface SwipeCardProps {
  card: Card
  paused: boolean
  onSwipe: (url: string, liked: boolean) => void
}

export function SwipeCard({ card, paused, onSwipe }: SwipeCardProps) {
  const x = useMotionValue(0)
  const rotate = useTransform(x, [-300, 300], [-15, 15])
  const likeOpacity = useTransform(x, [20, SWIPE_DISTANCE], [0, 1])
  const skipOpacity = useTransform(x, [-SWIPE_DISTANCE, -20], [1, 0])
  const reducedMotion = useReducedMotion()
  const leaving = useRef(false)

  async function leave(liked: boolean) {
    if (leaving.current) {
      return
    }
    leaving.current = true
    const distance = window.innerWidth
    await animate(x, liked ? distance : -distance, { duration: reducedMotion ? 0 : 0.25 })
    onSwipe(card.url, liked)
  }

  function handleDragEnd(_: unknown, { offset, velocity }: PanInfo) {
    const flicked = Math.abs(velocity.x) > SWIPE_VELOCITY && velocity.x * offset.x > 0
    if (Math.abs(offset.x) > SWIPE_DISTANCE || flicked) {
      void leave(offset.x > 0)
    }
  }

  useEffect(() => {
    function handleKey(event: KeyboardEvent) {
      if (paused || event.repeat) {
        return
      }
      if (event.key === 'ArrowRight') {
        void leave(true)
      } else if (event.key === 'ArrowLeft') {
        void leave(false)
      }
    }
    window.addEventListener('keydown', handleKey)
    return () => window.removeEventListener('keydown', handleKey)
  })

  return (
    <>
      <motion.article
        className="card"
        style={{ x, rotate }}
        drag="x"
        dragSnapToOrigin
        dragMomentum={false}
        onDragEnd={handleDragEnd}
      >
        <motion.span className="stamp like" style={{ opacity: likeOpacity }} aria-hidden="true">
          Like
        </motion.span>
        <motion.span className="stamp skip" style={{ opacity: skipOpacity }} aria-hidden="true">
          Skip
        </motion.span>
        <RecipeImage url={card.imageUrl} />
        <div className="card-text">
          <h2>{card.title}</h2>
          <RecipeDetails card={card} />
        </div>
      </motion.article>
      <div className="swipe-actions">
        <button type="button" className="skip-button" onClick={() => void leave(false)}>
          Skip
        </button>
        <button type="button" className="like-button" onClick={() => void leave(true)}>
          Like
        </button>
      </div>
    </>
  )
}
