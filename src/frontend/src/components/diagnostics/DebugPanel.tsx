import { useState } from 'react'
import { useDebugState } from '../../diagnostics/debugStore'
import { BatchTraceView } from './BatchTraceView'
import { QuizTraceView } from './QuizTraceView'

const WIDE_SCREEN = '(min-width: 1100px)'

export function DebugPanel() {
  const { quiz, batch, latest } = useDebugState()
  const [open, setOpen] = useState(() => window.matchMedia(WIDE_SCREEN).matches)
  const [pinnedTab, setPinnedTab] = useState<{ tab: 'quiz' | 'batch'; latest: typeof latest } | null>(null)

  if (!latest) {
    return null
  }

  const tab = pinnedTab?.latest === latest ? pinnedTab.tab : latest

  if (!open) {
    return (
      <button type="button" className="debug-toggle" onClick={() => setOpen(true)}>
        Debug
      </button>
    )
  }

  return (
    <aside className="debug-panel" aria-label="Debug">
      <div className="debug-header">
        <div role="tablist">
          {(['quiz', 'batch'] as const).map((name) => (
            <button
              key={name}
              type="button"
              role="tab"
              aria-selected={tab === name}
              disabled={(name === 'quiz' ? quiz : batch) === null}
              onClick={() => setPinnedTab({ tab: name, latest })}
            >
              {name === 'quiz' ? 'Quiz' : 'Batch'}
            </button>
          ))}
        </div>
        <button type="button" className="link-button" onClick={() => setOpen(false)}>
          Hide
        </button>
      </div>
      {tab === 'quiz' && quiz && <QuizTraceView trace={quiz} />}
      {tab === 'batch' && batch && <BatchTraceView trace={batch} />}
    </aside>
  )
}
