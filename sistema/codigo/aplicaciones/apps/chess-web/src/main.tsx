import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { Provider } from 'react-redux'
import { RouterProvider } from 'react-router-dom'
import { router } from './app/router'
import { store } from './app/store'
import { SessionBootstrap } from './features/auth/SessionBootstrap'
import { AccessProblemFeedback } from './features/auth/AccessProblemFeedback'
import { PreferencesBootstrap } from './features/auth/PreferencesBootstrap'
import { FeedbackProvider } from './components/FeedbackDialog'
import { NotificationRealtime } from './features/notifications/NotificationRealtime'
import { BoardAppearanceProvider } from './features/chess/BoardAppearanceProvider'
import './index.css'
import './responsive.css'

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <Provider store={store}>
      <FeedbackProvider>
        <SessionBootstrap>
          <AccessProblemFeedback />
          <PreferencesBootstrap />
          <NotificationRealtime />
          <BoardAppearanceProvider><RouterProvider router={router} /></BoardAppearanceProvider>
        </SessionBootstrap>
      </FeedbackProvider>
    </Provider>
  </StrictMode>,
)
