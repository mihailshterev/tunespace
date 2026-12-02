import httpClient from "@/shared/api/http-client";
import { BASE_URL } from "@/shared/utils/constants";
import type {
  AudienceInsights,
  RecommendationFeedback,
  DiscoverySettings,
  RecommendationsResponse,
  RecommendationFeedbackResponse,
  UserLocation,
  UserPreferences,
} from "@/features/discovery/types";

const baseUrl = `${BASE_URL}/MusicDiscovery`;

/** What the user asked for on the discovery page. */
export interface RecommendationQuery {
  /** Explicit preferences; when absent the server relies on the taste profile. */
  preferences?: UserPreferences | null;
  /** 0 = familiar, 1 = adventurous. Omit to use the saved value. */
  adventurousness?: number;
  includeKnownArtists?: boolean;
  useLocation?: boolean;
  /** Rerank and explain with the AI model (slower). */
  enhanced?: boolean;
}

export const getRecommendations = async (
  query: RecommendationQuery,
): Promise<RecommendationsResponse> => {
  const path = query.enhanced
    ? "recommendations/enhanced"
    : "recommendations";

  if (query.preferences && query.preferences.genres.length > 0) {
    const response = await httpClient.post(`${baseUrl}/${path}/preferences`, {
      ...query.preferences,
      adventurousness: query.adventurousness,
      includeKnownArtists: query.includeKnownArtists ?? false,
      useLocation: query.useLocation ?? true,
    });
    return response.data;
  }

  const params = new URLSearchParams();
  if (query.adventurousness !== undefined) {
    params.append("adventurousness", query.adventurousness.toString());
  }
  if (query.includeKnownArtists) {
    params.append("includeKnown", "true");
  }
  if (query.useLocation === false) {
    params.append("useLocation", "false");
  }

  const suffix = params.toString() ? `?${params.toString()}` : "";
  const response = await httpClient.get(`${baseUrl}/${path}${suffix}`);
  return response.data;
};

export const trackRecommendationFeedback = async (
  feedback: RecommendationFeedback,
): Promise<RecommendationFeedbackResponse> => {
  const response = await httpClient.post(`${baseUrl}/feedback`, feedback);
  return response.data;
};

export const getDiscoverySettings = async (): Promise<DiscoverySettings> => {
  const response = await httpClient.get(`${baseUrl}/settings`);
  return response.data;
};

export const setAdventurousness = async (
  adventurousness: number,
): Promise<void> => {
  await httpClient.put(`${baseUrl}/settings/adventurousness`, {
    adventurousness,
  });
};

/** Links a public Last.fm account. Rejects with a 404 when the user doesn't exist. */
export const linkLastFm = async (
  username: string,
): Promise<{ lastFmUsername: string }> => {
  const response = await httpClient.put(`${baseUrl}/settings/lastfm`, {
    username,
  });
  return response.data;
};

export const unlinkLastFm = async (): Promise<void> => {
  await httpClient.delete(`${baseUrl}/settings/lastfm`);
};

export const getBandAudience = async (
  bandId: string,
): Promise<AudienceInsights> => {
  const response = await httpClient.get(`${baseUrl}/bands/${bandId}/audience`);
  return response.data;
};

export const getCurrentLocation = async (): Promise<{
  latitude: number;
  longitude: number;
} | null> => {
  return new Promise((resolve) => {
    if (!navigator.geolocation) {
      resolve(null);
      return;
    }

    navigator.geolocation.getCurrentPosition(
      (position) => {
        resolve({
          latitude: position.coords.latitude,
          longitude: position.coords.longitude,
        });
      },
      (error) => {
        console.warn("Geolocation error:", error);
        resolve(null);
      },
      {
        timeout: 10000,
        maximumAge: 300000,
        enableHighAccuracy: false,
      }
    );
  });
};

export const getLocationFromCoordinates = async (
  latitude: number,
  longitude: number
): Promise<UserLocation | null> => {
  try {
    const response = await httpClient.get(
      `https://nominatim.openstreetmap.org/reverse?format=json&lat=${latitude}&lon=${longitude}&accept-language=en`
    );

    const data = response.data;

    if (data.address) {
      return {
        country: data.address.country || "Unknown",
        city:
          data.address.city ||
          data.address.town ||
          data.address.village ||
          "Unknown",
        latitude,
        longitude,
        detectionMethod: "coordinates",
      };
    }

    return null;
  } catch (error) {
    console.warn("Reverse geocoding error:", error);
    return null;
  }
};
