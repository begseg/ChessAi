import { useEffect, useId, useState, type ReactNode } from 'react'

export type GameSideTab = {
  id: string
  label: string
  icon?: ReactNode
  content: ReactNode
}

type GameSideTabsProps = {
  tabs: GameSideTab[]
  initialTab?: string
  activeTab?: string
  onTabChange?: (tabId: string) => void
  ariaLabel: string
  className?: string
}

export function GameSideTabs({ tabs, initialTab, activeTab: controlledActiveTab, onTabChange, ariaLabel, className = '' }: GameSideTabsProps) {
  const instanceId = useId()
  const firstTabId = tabs[0]?.id ?? ''
  const [internalActiveTab, setInternalActiveTab] = useState(initialTab && tabs.some((tab) => tab.id === initialTab) ? initialTab : firstTabId)
  const activeTab = controlledActiveTab && tabs.some((tab) => tab.id === controlledActiveTab) ? controlledActiveTab : internalActiveTab

  useEffect(() => {
    if (!tabs.some((tab) => tab.id === internalActiveTab)) setInternalActiveTab(firstTabId)
  }, [firstTabId, internalActiveTab, tabs])

  if (tabs.length === 0) return null

  return (
    <aside className={`game-side-tabs ${className}`.trim()} aria-label={ariaLabel}>
      <div className="game-side-tablist" role="tablist" aria-label={ariaLabel}>
        {tabs.map((tab) => {
          const selected = tab.id === activeTab
          return (
            <button
              key={tab.id}
              id={`${instanceId}-${tab.id}-tab`}
              type="button"
              role="tab"
              aria-selected={selected}
              aria-controls={`${instanceId}-${tab.id}-panel`}
              tabIndex={selected ? 0 : -1}
              onClick={() => {
                setInternalActiveTab(tab.id)
                onTabChange?.(tab.id)
              }}
            >
              {tab.icon && <span aria-hidden="true">{tab.icon}</span>}
              {tab.label}
            </button>
          )
        })}
      </div>
      <div className="game-side-tabpanels">
        {tabs.map((tab) => {
          const selected = tab.id === activeTab
          return (
            <div
              key={tab.id}
              id={`${instanceId}-${tab.id}-panel`}
              className="game-side-tabpanel"
              role="tabpanel"
              aria-labelledby={`${instanceId}-${tab.id}-tab`}
              hidden={!selected}
            >
              {tab.content}
            </div>
          )
        })}
      </div>
    </aside>
  )
}
