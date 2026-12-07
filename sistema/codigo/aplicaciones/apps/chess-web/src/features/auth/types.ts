export interface UserSession {
  userId: string
  email: string
  displayName: string
  userName?: string | null
  roles: string[]
  avatarUrl?: string | null
}

export interface AuthResponse {
  accessToken: string
  accessTokenExpiresAtUtc: string
  user: UserSession
}

export interface AccountSession {
  familyId: string
  createdAtUtc: string
  expiresAtUtc: string
  userAgent?: string
  ipAddress?: string
}

export interface Friend {
  userId: string
  displayName: string
  avatarUrl?: string | null
  rating: number
  addedAtUtc: string
  isOnline: boolean
}

export interface FriendCandidate {
  userId: string
  displayName: string
  avatarUrl?: string | null
}

export interface FriendRequest {
  id: string
  requesterUserId: string
  requesterName: string
  requesterAvatarUrl?: string | null
  recipientUserId: string
  recipientName: string
  recipientAvatarUrl?: string | null
  createdAtUtc: string
  isIncoming: boolean
}

export interface LoginInput {
  email: string
  password: string
}

export interface RegisterInput extends LoginInput {
  displayName: string
  userName: string
  termsAccepted: boolean
}
