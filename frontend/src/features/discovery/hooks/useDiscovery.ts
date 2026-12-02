import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { useCallback } from "react";
import {
  getDiscoverySettings,
  getRecommendations,
  linkLastFm,
  setAdventurousness,
  trackRecommendationFeedback,
  unlinkLastFm,
  type RecommendationQuery,
} from "@/features/discovery/api/music-discovery.service";
import type {
  Recommendation,
  RecommendationFeedback,
  RecommendationsResponse,
} from "@/features/discovery/types";

const RECOMMENDATIONS_KEY = "recommendations";
const SETTINGS_KEY = "discoverySettings";

export const useRecommendations = (
  query: RecommendationQuery,
  enabled = true,
) =>
  useQuery({
    queryKey: [RECOMMENDATIONS_KEY, query],
    queryFn: () => getRecommendations(query),
    enabled,
    staleTime: 10 * 60 * 1000,
    refetchOnWindowFocus: false,
    retry: 1,
  });

/**
 * Sends reactions to recommendations. A rejected artist is removed from every loaded list right away;
 * other reactions don't trigger a refetch, so the list stays stable while the user browses it.
 */
export const useRecommendationFeedback = () => {
  const queryClient = useQueryClient();

  const mutation = useMutation({
    mutationFn: (feedback: RecommendationFeedback) =>
      trackRecommendationFeedback(feedback),
  });

  const sendFeedback = useCallback(
    (recommendation: Recommendation, feedback: Omit<RecommendationFeedback, "artistName" | "genres">) => {
      if (
        feedback.interactionType === "dislike" ||
        feedback.interactionType === "not_interested"
      ) {
        queryClient.setQueriesData<RecommendationsResponse>(
          { queryKey: [RECOMMENDATIONS_KEY] },
          (data) =>
            data && {
              ...data,
              recommendations: data.recommendations.filter(
                (r) => r.name !== recommendation.name,
              ),
            },
        );
      }

      mutation.mutate({
        ...feedback,
        artistName: recommendation.name,
        genres: recommendation.genres,
      });
    },
    [mutation, queryClient],
  );

  return { sendFeedback, isSending: mutation.isPending };
};

export const useDiscoverySettings = () => {
  const queryClient = useQueryClient();

  const settings = useQuery({
    queryKey: [SETTINGS_KEY],
    queryFn: getDiscoverySettings,
    staleTime: 5 * 60 * 1000,
  });

  const refreshAll = () => {
    queryClient.invalidateQueries({ queryKey: [SETTINGS_KEY] });
    queryClient.invalidateQueries({ queryKey: [RECOMMENDATIONS_KEY] });
  };

  const adventurousness = useMutation({
    mutationFn: setAdventurousness,
    onSuccess: () => queryClient.invalidateQueries({ queryKey: [SETTINGS_KEY] }),
  });

  const link = useMutation({ mutationFn: linkLastFm, onSuccess: refreshAll });
  const unlink = useMutation({ mutationFn: unlinkLastFm, onSuccess: refreshAll });

  return {
    settings: settings.data,
    isLoading: settings.isLoading,
    saveAdventurousness: adventurousness.mutate,
    linkLastFm: link.mutateAsync,
    isLinking: link.isPending,
    unlinkLastFm: unlink.mutate,
    isUnlinking: unlink.isPending,
  };
};
