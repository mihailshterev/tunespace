/** A recommended artist, as returned by the MusicDiscovery API. */
export default interface Recommendation {
  id?: string | null;
  name: string;
  description?: string | null;
  genres: string[];
  location: string;
  listeners: number;
  imageUrl: string;
  /** Base64 cover image of a TuneSpace band. */
  coverImage?: string | null;
  externalUrl: string;
  externalUrls: Record<string, string>;
  isRegistered: boolean;
  isNewRelease: boolean;
  /** 0-1. */
  relevanceScore: number;
  /** 0-1; the AI's confidence when it reranked the list, otherwise the relevance. */
  confidenceScore: number;
  sources: string[];
  /** Why this artist was recommended, most useful first. */
  reasons: string[];
  nextEventDate?: string | null;
  nextEventLocation?: string | null;
  /** Whether the AI reranker scored this recommendation. */
  isEnhancedAI: boolean;
}
