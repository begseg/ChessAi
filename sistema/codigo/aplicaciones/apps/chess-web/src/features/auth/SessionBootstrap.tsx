import { useEffect, useRef, type PropsWithChildren } from 'react'
import { useAppDispatch, useAppSelector } from '../../app/hooks'
import { setSessionRefreshHandler, setUnauthorizedHandler } from '../../infrastructure/http/apiClient'
import { authApi } from './authApi'
import { restoreSession, sessionExpired, sessionRefreshed } from './authSlice'
import { currentAuthReturnPath } from './authNavigation'

export function SessionBootstrap({ children }: PropsWithChildren) {
  const dispatch = useAppDispatch()
  const status = useAppSelector((state) => state.auth.status)
  const accessToken = useAppSelector((state) => state.auth.accessToken)
  const expiringSession = useRef(false)

  const expireSession = () => {
    if (expiringSession.current) return
    expiringSession.current = true
    dispatch(sessionExpired())
    const returnPath = currentAuthReturnPath()
    window.dispatchEvent(new CustomEvent('chess:session-expired', { detail: { returnPath } }))
  }

  useEffect(() => {
    setUnauthorizedHandler(expireSession)
    setSessionRefreshHandler(async () => {
      const response = await authApi.refresh()
      dispatch(sessionRefreshed(response))
      return response.accessToken
    })
    return () => {
      setUnauthorizedHandler(null)
      setSessionRefreshHandler(null)
    }
  }, [dispatch])

  useEffect(() => {
    // A fresh login/refresh is allowed to report a future expiration.
    if (accessToken) expiringSession.current = false
  }, [accessToken])

  useEffect(() => {
    if (status === 'idle') {
      void dispatch(restoreSession())
    }
  }, [dispatch, status])

  return children
}
