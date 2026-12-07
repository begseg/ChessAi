import { useEffect } from 'react'
import { useFeedback } from '../../components/FeedbackDialog'
import { setAccessProblemHandler } from '../../infrastructure/http/apiClient'
import { router } from '../../app/router'
import { safeAuthReturnPath } from './authNavigation'

/** Displays safe, actionable authorization feedback for all API callers. */
export function AccessProblemFeedback() {
  const feedback = useFeedback()
  useEffect(() => {
    setAccessProblemHandler((problem) => feedback.error(problem.title, problem.message))
    const sessionExpired = (event: Event) => {
      const returnPath = event instanceof CustomEvent
        ? safeAuthReturnPath(event.detail?.returnPath)
        : '/inicio'
      // The global component intentionally lives outside RouterProvider so it
      // can receive failures from every API caller. The shared router lets us
      // perform the same safe Login redirect as legacy without a page reload.
      void router.navigate(`/login?returnUrl=${encodeURIComponent(returnPath)}&session=expired`, { replace: true })
    }
    window.addEventListener('chess:session-expired', sessionExpired)
    return () => {
      setAccessProblemHandler(null)
      window.removeEventListener('chess:session-expired', sessionExpired)
    }
  }, [feedback])
  return null
}
