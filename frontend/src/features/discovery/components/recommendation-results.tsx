import { useState } from "react";
import { Brain, Headphones, RefreshCw, Sparkles } from "lucide-react";
import { Badge } from "@/shared/ui/badge";
import { Button } from "@/shared/ui/button";
import Loading from "@/shared/ui/loading";
import { TooltipProvider } from "@/shared/ui/tooltip";
import type { RecommendationQuery } from "@/features/discovery/api/music-discovery.service";
import {
  useRecommendationFeedback,
  useRecommendations,
} from "@/features/discovery/hooks/useDiscovery";
import type { InteractionType, Recommendation } from "@/features/discovery/types";
import RecommendationCard from "./recommendation-card";
import ShareArtistModal from "./share-artist-modal";
import ExternalArtistModal from "./external-artist-modal";

interface RecommendationResultsProps {
  query: RecommendationQuery;
  onSetPreferences: () => void;
}

const RecommendationResults = ({
  query,
  onSetPreferences,
}: RecommendationResultsProps) => {
  const { data, isLoading, isFetching, error, refetch } =
    useRecommendations(query);
  const { sendFeedback } = useRecommendationFeedback();
  const [sharing, setSharing] = useState<Recommendation | null>(null);
  const [searchingFor, setSearchingFor] = useState<string | null>(null);

  const handleFeedback = (
    recommendation: Recommendation,
    interactionType: InteractionType,
  ) => sendFeedback(recommendation, { interactionType });

  if (isLoading) {
    return (
      <div className="flex min-h-[400px] flex-col items-center justify-center gap-4 p-12 text-center">
        <div className="rounded-2xl border border-primary/20 bg-primary/10 p-4">
          {query.enhanced ? (
            <Brain className="h-8 w-8 animate-pulse text-primary" />
          ) : (
            <Headphones className="h-8 w-8 animate-pulse text-primary" />
          )}
        </div>
        <div>
          <div className="mb-1 text-xl font-semibold">
            {query.enhanced
              ? "The AI is curating your list…"
              : "Discovering new artists…"}
          </div>
          <div className="text-sm text-muted-foreground">
            {query.enhanced
              ? "Ranking and explaining picks takes a little longer."
              : "Searching the underground and your local scene."}
          </div>
        </div>
        <Loading />
      </div>
    );
  }

  if (error) {
    return (
      <div className="my-6 flex flex-col items-center gap-3 rounded-2xl border border-destructive/20 bg-destructive/10 p-8 text-center">
        <div className="font-semibold text-destructive">
          Couldn&apos;t load recommendations
        </div>
        <div className="text-sm text-muted-foreground">
          Something went wrong on our side. Try again in a moment.
        </div>
        <Button variant="outline" size="sm" onClick={() => refetch()}>
          Try again
        </Button>
      </div>
    );
  }

  const recommendations = data?.recommendations ?? [];
  const hasProfile = (data?.profileSources.length ?? 0) > 0;

  return (
    <TooltipProvider>
      <div className="py-6">
        <div className="mb-6 flex flex-wrap items-center justify-between gap-3">
          <div className="flex flex-wrap items-center gap-2 text-sm text-muted-foreground">
            <span>{data?.message}</span>
            {data?.location && (
              <Badge variant="outline" className="text-xs">
                {data.location}
              </Badge>
            )}
            {query.enhanced && data && !data.usedAI && (
              <Badge variant="secondary" className="text-xs">
                AI unavailable — showing standard ranking
              </Badge>
            )}
            {data?.usedAI && (
              <Badge variant="secondary" className="gap-1 text-xs">
                <Sparkles className="h-3 w-3" />
                AI-curated
              </Badge>
            )}
          </div>
          <Button
            onClick={() => refetch()}
            variant="outline"
            size="sm"
            disabled={isFetching}
          >
            <RefreshCw
              className={`mr-2 h-4 w-4 ${isFetching ? "animate-spin" : ""}`}
            />
            Refresh
          </Button>
        </div>

        {!hasProfile && (
          <div className="mb-6 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-primary/20 bg-primary/5 p-4 text-sm">
            <span>
              We don&apos;t know your taste yet. Pick a few genres, connect
              Spotify, or follow some bands to get personal recommendations.
            </span>
            <Button size="sm" onClick={onSetPreferences}>
              Pick genres
            </Button>
          </div>
        )}

        {recommendations.length === 0 ? (
          <div className="flex flex-col items-center gap-3 rounded-2xl border border-border/50 bg-secondary/20 p-12 text-center">
            <h3 className="text-lg font-semibold">No recommendations yet</h3>
            <p className="max-w-md text-sm text-muted-foreground">
              Try more genres, turn up the discovery slider, or turn off
              &quot;Favour my area&quot;.
            </p>
          </div>
        ) : (
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
            {recommendations.map((recommendation) => (
              <RecommendationCard
                key={recommendation.id ?? recommendation.name}
                recommendation={recommendation}
                showConfidence={!!data?.usedAI && recommendation.isEnhancedAI}
                onFeedback={handleFeedback}
                onShare={setSharing}
                onFindExternally={(r) => setSearchingFor(r.name)}
              />
            ))}
          </div>
        )}
      </div>

      {sharing && (
        <ShareArtistModal
          isOpen
          onClose={() => setSharing(null)}
          artist={{
            id: sharing.id ?? undefined,
            name: sharing.name,
            location: sharing.location,
            genres: sharing.genres,
            listeners: sharing.listeners,
            imageUrl: sharing.imageUrl,
            externalUrl: sharing.externalUrl,
            coverImage: sharing.coverImage ?? undefined,
            relevanceScore: sharing.relevanceScore,
            isRegistered: sharing.isRegistered,
          }}
        />
      )}
      <ExternalArtistModal
        isOpen={searchingFor !== null}
        onClose={() => setSearchingFor(null)}
        artistName={searchingFor ?? ""}
      />
    </TooltipProvider>
  );
};

export default RecommendationResults;
