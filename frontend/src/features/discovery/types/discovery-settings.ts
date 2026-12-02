export default interface DiscoverySettings {
  /** 0 = familiar, 1 = adventurous. */
  adventurousness: number;
  adventurousnessSetByUser: boolean;
  lastFmUsername?: string | null;
  /** False while Last.fm is switched off on the server (its API is Pro-only since 1 December 2026). */
  lastFmAvailable: boolean;
}

export interface NamedCount {
  name: string;
  count: number;
}

/** Anonymous, aggregated insights for band members. */
export interface AudienceInsights {
  followers: number;
  potentialFans: number;
  timesRecommended: number;
  positiveReactions: number;
  topFanGenres: NamedCount[];
  potentialFanLocations: NamedCount[];
  fansAlsoFollow: NamedCount[];
}
