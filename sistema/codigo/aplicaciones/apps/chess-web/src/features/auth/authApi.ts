import { apiClient } from "../../infrastructure/http/apiClient";
import type {
  AccountSession,
  AuthResponse,
  Friend,
  FriendCandidate,
  FriendRequest,
  LoginInput,
  RegisterInput,
} from "./types";
import type { UserPreferences } from "./preferences";

export type ProfileDashboard = {
  displayName: string;
  userName: string;
  email: string;
  firstName: string;
  lastName: string;
  countryId: string | null;
  countryName: string | null;
  countryFlagPath: string | null;
  documentType: string | null;
  documentNumber: string | null;
  phoneNumber: string | null;
  avatarUrl: string | null;
  memberSinceUtc: string;
  followers: number;
  friendCount: number;
  completedGames: number;
  completedLessons: number;
  standardRating: {
    rating: number;
    gamesPlayed: number;
    updatedAtUtc: string | null;
  };
  rhythmActivity: { key: string; name: string; gamesPlayed: number }[];
  ratingPools: {
    key: string;
    name: string;
    rating: number;
    gamesPlayed: number;
    hasRecord: boolean;
  }[];
  recentGames: {
    gameId: string;
    opponentName: string;
    result: string;
    score: string;
    moveCount: number;
    finishedAtUtc: string;
    ratingAfter: number | null;
  }[];
  tournamentTrophies: {
    tournamentId: string;
    tournamentName: string;
    rank: number;
    score: number;
    finishedAtUtc: string;
  }[];
  tournamentParticipations: {
    tournamentId: string;
    tournamentName: string;
    tournamentStatus: string;
    participantStatus: string;
    type: string;
    gameMode: string;
    variant: string;
    startsAtUtc: string;
    endsAtUtc: string;
    score: number;
    rank: number | null;
  }[];
  academyMemberships: {
    academyId: string;
    academyName: string;
    academyLogoPath: string | null;
    relationship: string;
    joinedAtUtc: string;
  }[];
  courseEnrollments: {
    enrollmentId: string;
    academyId: string;
    academyName: string;
    courseId: string;
    courseName: string;
    offeringId: string;
    offeringName: string;
    status: string;
    startsAtUtc: string;
    endsAtUtc: string;
    enrolledAtUtc: string;
    availableSessions: number;
  }[];
};

export type ProfileCountry = {
  id: string;
  code: string;
  name: string;
  flagImagePath: string | null;
};
export type UpdateProfileInput = {
  displayName: string;
  firstName: string;
  lastName: string;
  countryId: string | null;
  documentType: string | null;
  documentNumber: string | null;
  phoneNumber: string | null;
};

export const authApi = {
  async login(input: LoginInput) {
    const { data } = await apiClient.post<AuthResponse>("/auth/login", input);
    return data;
  },
  async register(input: RegisterInput) {
    const { data } = await apiClient.post<AuthResponse>(
      "/auth/register",
      input,
    );
    return data;
  },
  async refresh() {
    const { data } = await apiClient.post<AuthResponse>("/auth/refresh");
    return data;
  },
  async logout() {
    await apiClient.post("/auth/logout");
  },
  async changePassword(input: {
    currentPassword: string;
    newPassword: string;
  }) {
    await apiClient.put("/auth/password", input);
  },
  async requestPasswordReset(email: string) {
    await apiClient.post("/auth/password-reset-requests", { email });
  },
  async resetPassword(input: { token: string; newPassword: string }) {
    await apiClient.post("/auth/password-resets", input);
  },
  async updateProfile(input: UpdateProfileInput) {
    const { data } = await apiClient.put("/session/profile", input);
    return data;
  },
  async uploadAvatar(file: File) {
    const form = new FormData();
    form.append("avatar", file);
    const { data } = await apiClient.post<AuthResponse["user"]>(
      "/session/avatar",
      form,
      { headers: { "Content-Type": "multipart/form-data" } },
    );
    return data;
  },
  async removeAvatar() {
    const { data } =
      await apiClient.delete<AuthResponse["user"]>("/session/avatar");
    return data;
  },
  async requestEmailChange(input: {
    newEmail: string;
    currentPassword: string;
  }) {
    await apiClient.post("/session/email-change-requests", input);
  },
  async listCountries() {
    const { data } = await apiClient.get<ProfileCountry[]>(
      "/management/countries",
    );
    return data;
  },
  async getPreferences() {
    const { data } = await apiClient.get<UserPreferences>(
      "/session/preferences",
    );
    return data;
  },
  async updatePreferences(input: UserPreferences) {
    const { data } = await apiClient.put<UserPreferences>(
      "/session/preferences",
      input,
    );
    return data;
  },
  async getAppearanceCatalog() {
    const { data } = await apiClient.get<{
      boardThemes: { id: string; name: string }[];
      pieceCollections: { id: string; name: string }[];
      pieceVariants: { id: string; pieceCollectionId: string; name: string }[];
      boardBorders: { id: string; name: string }[];
    }>("/appearance");
    return data;
  },
  async getPersonalRating() {
    const { data } = await apiClient.get<{
      rating: number;
      gamesPlayed: number;
      updatedAtUtc: string | null;
      initialRating: number;
      kFactor: number;
    }>("/session/rating");
    return data;
  },
  async getPersonalRatingHistory() {
    const { data } = await apiClient.get<
      {
        gameId: string;
        previousRating: number;
        newRating: number;
        delta: number;
        outcome: "Win" | "Loss" | "Draw";
        createdAtUtc: string;
        opponentPreviousRating?: number | null;
        expectedScore?: number | null;
        kFactor?: number;
      }[]
    >("/session/rating/history");
    return data;
  },
  async getProfileDashboard() {
    const { data } =
      await apiClient.get<ProfileDashboard>("/session/dashboard");
    return data;
  },
  async listSessions() {
    const { data } = await apiClient.get<AccountSession[]>("/auth/sessions");
    return data;
  },
  async revokeSession(familyId: string) {
    await apiClient.delete(`/auth/sessions/${familyId}`);
  },
  async listFriends() {
    const { data } = await apiClient.get<Friend[]>("/session/friends");
    return data;
  },
  async findFriendCandidates(search: string, page = 1) {
    const { data } = await apiClient.get<{
      items: FriendCandidate[];
      page: number;
      pageSize: number;
      totalCount: number;
      totalPages: number;
    }>("/session/friends/candidates", {
      params: { search, page, pageSize: 10 },
    });
    return data;
  },
  async listFriendRequests() {
    const { data } = await apiClient.get<FriendRequest[]>(
      "/session/friend-requests",
    );
    return data;
  },
  async sendFriendRequest(userId: string) {
    const { data } = await apiClient.post<FriendRequest>(
      "/session/friend-requests",
      { userId },
    );
    return data;
  },
  async acceptFriendRequest(requestId: string) {
    const { data } = await apiClient.post<Friend>(
      `/session/friend-requests/${requestId}/accept`,
    );
    return data;
  },
  async declineFriendRequest(requestId: string) {
    await apiClient.post(`/session/friend-requests/${requestId}/decline`);
  },
  async removeFriend(userId: string) {
    await apiClient.delete(`/session/friends/${userId}`);
  },
};
