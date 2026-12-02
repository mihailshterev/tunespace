export type InteractionType =
  | "like"
  | "dislike"
  | "not_interested"
  | "rating"
  | "click"
  | "play"
  | "follow"
  | "share"
  | "save";

export default interface RecommendationFeedback {
  artistName: string;
  interactionType: InteractionType;
  rating?: number;
  genres?: string[];
}
