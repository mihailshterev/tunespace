import { useState } from "react";
import { useNavigate } from "react-router";
import {
  AudioWaveform,
  CalendarDays,
  ExternalLink,
  MapPin,
  Music,
  Share2,
  Sparkles,
  ThumbsDown,
  ThumbsUp,
  Users,
} from "lucide-react";
import { Badge } from "@/shared/ui/badge";
import { Button } from "@/shared/ui/button";
import { Card, CardContent } from "@/shared/ui/card";
import {
  Tooltip,
  TooltipContent,
  TooltipTrigger,
} from "@/shared/ui/tooltip";
import PlayOnSpotifyButton from "@/shared/spotify/player/play-on-spotify-button";
import type { Recommendation } from "@/features/discovery/types";
import type { InteractionType } from "@/features/discovery/types";

interface RecommendationCardProps {
  recommendation: Recommendation;
  showConfidence: boolean;
  onFeedback: (
    recommendation: Recommendation,
    interactionType: InteractionType,
  ) => void;
  onShare: (recommendation: Recommendation) => void;
  onFindExternally: (recommendation: Recommendation) => void;
}

const SITE_LABELS: Record<string, string> = {
  bandcamp: "Bandcamp",
  spotify: "Spotify",
  lastfm: "Last.fm",
  musicbrainz: "MusicBrainz",
};

/** The best link to listen to an artist: Bandcamp first (it pays artists best), then Spotify, then the rest. */
const getListenLink = (recommendation: Recommendation) => {
  for (const site of ["bandcamp", "spotify", "lastfm", "musicbrainz"]) {
    const url = recommendation.externalUrls?.[site];
    if (url) return { url, label: SITE_LABELS[site] };
  }
  return recommendation.externalUrl
    ? { url: recommendation.externalUrl, label: "Website" }
    : null;
};

const formatListeners = (listeners: number) =>
  listeners >= 1000
    ? `${(listeners / 1000).toFixed(listeners >= 10000 ? 0 : 1)}k listeners`
    : `${listeners} listeners`;

const formatEventDate = (date: string) =>
  new Date(date).toLocaleDateString(undefined, {
    day: "numeric",
    month: "short",
  });

const RecommendationCard = ({
  recommendation,
  showConfidence,
  onFeedback,
  onShare,
  onFindExternally,
}: RecommendationCardProps) => {
  const navigate = useNavigate();
  const [reaction, setReaction] = useState<"like" | null>(null);
  const listenLink = getListenLink(recommendation);
  const isAIPick = recommendation.sources.includes("AI pick");
  const image =
    recommendation.isRegistered && recommendation.coverImage
      ? `data:image/jpeg;base64,${recommendation.coverImage}`
      : recommendation.imageUrl;

  const openDetails = () => {
    onFeedback(recommendation, "click");
    if (recommendation.isRegistered && recommendation.id) {
      navigate(`/band/${recommendation.id}`);
    } else if (listenLink) {
      window.open(listenLink.url, "_blank", "noopener,noreferrer");
    } else {
      onFindExternally(recommendation);
    }
  };

  return (
    <Card className="group flex h-full flex-col overflow-hidden transition-all duration-200 hover:shadow-lg hover:shadow-primary/10">
      <div className="relative h-36 bg-gradient-to-br from-primary/15 via-primary/5 to-transparent">
        {image ? (
          <img
            src={image}
            alt={recommendation.name}
            className="h-full w-full object-cover"
            onError={(e) => {
              e.currentTarget.style.display = "none";
            }}
          />
        ) : (
          <div className="flex h-full items-center justify-center">
            <Music className="h-10 w-10 text-primary/40" />
          </div>
        )}

        <div className="absolute left-3 top-3 flex flex-wrap gap-1.5">
          {recommendation.isRegistered && (
            <Badge className="gap-1 border-0 bg-green-600 text-white">
              <AudioWaveform className="h-3 w-3" />
              On TuneSpace
            </Badge>
          )}
          {isAIPick && (
            <Badge className="gap-1 border-0 bg-primary text-primary-foreground">
              <Sparkles className="h-3 w-3" />
              AI pick
            </Badge>
          )}
          {recommendation.isNewRelease && !recommendation.isRegistered && (
            <Badge variant="secondary">New release</Badge>
          )}
        </div>

        {showConfidence && (
          <Tooltip>
            <TooltipTrigger asChild>
              <Badge
                variant="secondary"
                className="absolute right-3 top-3 bg-background/90"
              >
                {Math.round(recommendation.confidenceScore * 100)}% match
              </Badge>
            </TooltipTrigger>
            <TooltipContent>
              <p>How well the AI thinks this fits your taste</p>
            </TooltipContent>
          </Tooltip>
        )}
      </div>

      <CardContent className="flex flex-1 flex-col gap-3 p-4">
        <div className="space-y-1">
          <h3 className="line-clamp-1 text-lg font-bold transition-colors group-hover:text-primary">
            {recommendation.name}
          </h3>
          <div className="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs text-muted-foreground">
            {recommendation.location && (
              <span className="flex items-center gap-1">
                <MapPin className="h-3.5 w-3.5 text-primary/70" />
                {recommendation.location}
              </span>
            )}
            {recommendation.listeners > 0 && (
              <span className="flex items-center gap-1">
                <Users className="h-3.5 w-3.5" />
                {formatListeners(recommendation.listeners)}
              </span>
            )}
          </div>
        </div>

        {recommendation.reasons.length > 0 && (
          <ul className="space-y-1 rounded-lg border border-border/40 bg-secondary/30 p-2.5 text-xs text-muted-foreground">
            {recommendation.reasons.map((reason) => (
              <li key={reason} className="flex gap-1.5">
                <span className="text-primary">•</span>
                <span>{reason}</span>
              </li>
            ))}
          </ul>
        )}

        {recommendation.nextEventDate && (
          <div className="flex items-center gap-1.5 text-xs font-medium text-primary">
            <CalendarDays className="h-3.5 w-3.5" />
            Next show {formatEventDate(recommendation.nextEventDate)}
            {recommendation.nextEventLocation &&
              ` · ${recommendation.nextEventLocation}`}
          </div>
        )}

        {recommendation.genres.length > 0 && (
          <div className="flex flex-wrap gap-1">
            {recommendation.genres.slice(0, 4).map((genre) => (
              <Badge key={genre} variant="outline" className="text-xs">
                {genre}
              </Badge>
            ))}
          </div>
        )}

        <div className="mt-auto space-y-2 pt-1">
          <div className="flex gap-2">
            <Button size="sm" className="flex-1" onClick={openDetails}>
              {recommendation.isRegistered ? (
                <>
                  <Music className="mr-2 h-4 w-4" />
                  View band
                </>
              ) : (
                <>
                  <ExternalLink className="mr-2 h-4 w-4" />
                  {listenLink ? listenLink.label : "Find on Spotify"}
                </>
              )}
            </Button>
            {recommendation.externalUrls?.spotify && (
              <span
                onClickCapture={() => onFeedback(recommendation, "play")}
              >
                <PlayOnSpotifyButton
                  spotify={recommendation.externalUrls.spotify}
                  meta={{ title: recommendation.name, imageUrl: image }}
                  label=""
                  variant="outline"
                  aria-label={`Play ${recommendation.name}`}
                />
              </span>
            )}
          </div>

          <div className="flex items-center justify-between gap-2">
            <div className="flex gap-1">
              <Tooltip>
                <TooltipTrigger asChild>
                  <Button
                    size="sm"
                    variant={reaction === "like" ? "default" : "outline"}
                    className="h-8 w-8 p-0"
                    aria-label="I like this"
                    onClick={() => {
                      setReaction("like");
                      onFeedback(recommendation, "like");
                    }}
                  >
                    <ThumbsUp className="h-3.5 w-3.5" />
                  </Button>
                </TooltipTrigger>
                <TooltipContent>
                  <p>More like this</p>
                </TooltipContent>
              </Tooltip>
              <Tooltip>
                <TooltipTrigger asChild>
                  <Button
                    size="sm"
                    variant="outline"
                    className="h-8 w-8 p-0"
                    aria-label="Not for me"
                    onClick={() => onFeedback(recommendation, "not_interested")}
                  >
                    <ThumbsDown className="h-3.5 w-3.5" />
                  </Button>
                </TooltipTrigger>
                <TooltipContent>
                  <p>Not for me — won't be recommended again</p>
                </TooltipContent>
              </Tooltip>
            </div>
            <Button
              size="sm"
              variant="ghost"
              className="h-8 text-xs"
              onClick={() => {
                onFeedback(recommendation, "share");
                onShare(recommendation);
              }}
            >
              <Share2 className="mr-1.5 h-3.5 w-3.5" />
              Share
            </Button>
          </div>
        </div>
      </CardContent>
    </Card>
  );
};

export default RecommendationCard;
