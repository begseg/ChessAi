import { useEffect, useRef } from 'react'
import { useLocation } from 'react-router-dom'

/** Moves keyboard context to the newly rendered route, not on the initial page load. */
export function RouteMainFocus() {
  const location = useLocation()
  const firstLocationKey = useRef(location.key)

  useEffect(() => {
    if (location.key === firstLocationKey.current) return
    document.getElementById('main-content')?.focus()
  }, [location.key])

  return null
}
