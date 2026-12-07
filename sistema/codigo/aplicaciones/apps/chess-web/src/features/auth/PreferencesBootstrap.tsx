import { useEffect } from 'react'
import { useAppDispatch, useAppSelector } from '../../app/hooks'
import { authApi } from './authApi'
import { sessionPreferencesUpdated } from './authSlice'
import { readLocalPreferences } from './preferences'

export function PreferencesBootstrap() {
  const dispatch = useAppDispatch()
  const userId = useAppSelector((state) => state.auth.user?.userId)
  const accessToken = useAppSelector((state) => state.auth.accessToken)
  const reducedMotion = useAppSelector((state) => state.auth.preferences.reducedMotion)

  useEffect(() => {
    document.documentElement.classList.toggle('reduce-motion', reducedMotion)
  }, [reducedMotion])

  useEffect(() => {
    if (!userId || !accessToken) return
    let cancelled = false
    dispatch(sessionPreferencesUpdated(readLocalPreferences(userId)))
    void authApi.getPreferences()
      .then((preferences) => {
        if (!cancelled) dispatch(sessionPreferencesUpdated(preferences))
      })
      .catch(() => undefined)
    return () => { cancelled = true }
  }, [accessToken, dispatch, userId])

  return null
}
