import { createAsyncThunk, createSlice, type PayloadAction } from '@reduxjs/toolkit'
import { setAccessToken } from '../../infrastructure/http/apiClient'
import { authApi } from './authApi'
import type { AuthResponse, LoginInput, RegisterInput, UserSession } from './types'
import { defaultUserPreferences, persistLocalPreferences, type UserPreferences } from './preferences'

export type { UserPreferences } from './preferences'

interface AuthState {
  user: UserSession | null
  accessToken: string | null
  status: 'idle' | 'loading' | 'authenticated' | 'anonymous'
  error: string | null
  preferences: UserPreferences
}

const initialState: AuthState = {
  user: null,
  accessToken: null,
  status: 'idle',
  error: null,
  preferences: defaultUserPreferences(),
}

const errorMessage = (error: unknown) => {
  if (typeof error === 'object' && error !== null && 'response' in error) {
    const response = (error as { response?: { data?: { detail?: string } } }).response
    return response?.data?.detail ?? 'No se pudo completar la solicitud.'
  }
  return 'No se pudo conectar con el servidor.'
}

export const login = createAsyncThunk<AuthResponse, LoginInput, { rejectValue: string }>(
  'auth/login',
  async (input, { rejectWithValue }) => {
    try {
      return await authApi.login(input)
    } catch (error) {
      return rejectWithValue(errorMessage(error))
    }
  },
)

export const register = createAsyncThunk<AuthResponse, RegisterInput, { rejectValue: string }>(
  'auth/register',
  async (input, { rejectWithValue }) => {
    try {
      return await authApi.register(input)
    } catch (error) {
      return rejectWithValue(errorMessage(error))
    }
  },
)

export const restoreSession = createAsyncThunk<AuthResponse, void, { rejectValue: string }>(
  'auth/restore',
  async (_, { rejectWithValue }) => {
    try {
      return await authApi.refresh()
    } catch {
      return rejectWithValue('anonymous')
    }
  },
)

export const logout = createAsyncThunk('auth/logout', async () => {
  await authApi.logout()
})

const applySession = (state: AuthState, action: PayloadAction<AuthResponse>) => {
  const response = action.payload
  state.user = response.user
  state.accessToken = response.accessToken
  state.status = 'authenticated'
  state.error = null
  setAccessToken(response.accessToken)
}

const clearSession = (state: AuthState) => {
  state.user = null
  state.accessToken = null
  state.status = 'anonymous'
  state.preferences = defaultUserPreferences()
  setAccessToken(null)
}

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    sessionProfileUpdated(state, action: PayloadAction<UserSession>) {
      state.user = action.payload
    },
    sessionRefreshed(state, action: PayloadAction<AuthResponse>) {
      applySession(state, action)
    },
    sessionPreferencesUpdated(state, action: PayloadAction<UserPreferences>) {
      const preferences = { ...defaultUserPreferences(), ...action.payload }
      state.preferences = preferences
      persistLocalPreferences(preferences, state.user?.userId)
    },
    sessionExpired(state) {
      clearSession(state)
    },
    clearAuthError(state) {
      state.error = null
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(login.pending, (state) => {
        state.status = 'loading'
        state.error = null
      })
      .addCase(register.pending, (state) => {
        state.status = 'loading'
        state.error = null
      })
      .addCase(restoreSession.pending, (state) => {
        state.status = 'loading'
        state.error = null
      })
      .addCase(login.fulfilled, applySession)
      .addCase(register.fulfilled, applySession)
      .addCase(restoreSession.fulfilled, applySession)
      .addCase(login.rejected, (state, action) => {
        state.status = 'anonymous'
        state.error = action.payload ?? 'No se pudo iniciar sesión.'
      })
      .addCase(register.rejected, (state, action) => {
        state.status = 'anonymous'
        state.error = action.payload ?? 'No se pudo crear la cuenta.'
      })
      .addCase(restoreSession.rejected, (state) => {
        clearSession(state)
      })
      .addCase(logout.fulfilled, (state) => {
        clearSession(state)
      })
      .addCase(logout.rejected, (state) => {
        // The server can be unreachable after it already invalidated the
        // cookie. Never leave a stale local identity visible in that case.
        clearSession(state)
      })
  },
})

export const { clearAuthError, sessionExpired, sessionPreferencesUpdated, sessionProfileUpdated, sessionRefreshed } = authSlice.actions
export const authReducer = authSlice.reducer
