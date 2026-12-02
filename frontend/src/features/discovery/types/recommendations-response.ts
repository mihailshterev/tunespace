import type Recommendation from "./recommendation";

export default interface RecommendationsResponse {
  message: string;
  hasSpotifyConnection: boolean;
  usedAI: boolean;
  /** Where the taste profile came from, e.g. "Spotify", "Last.fm", "TuneSpace", "Preferences". */
  profileSources: string[];
  adventurousness: number;
  location?: string | null;
  totalRecommendations: number;
  processedAt: string;
  recommendations: Recommendation[];
}
