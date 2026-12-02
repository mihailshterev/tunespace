import { useQuery } from "@tanstack/react-query";
import { Compass } from "lucide-react";
import { Badge } from "@/shared/ui/badge";
import { Card, CardContent, CardHeader, CardTitle } from "@/shared/ui/card";
import Loading from "@/shared/ui/loading";
import { getBandAudience } from "@/features/discovery/api/music-discovery.service";
import type { NamedCount } from "@/features/discovery/types";

interface AudienceInsightsCardProps {
  bandId: string;
}

const Stat = ({ value, label }: { value: number; label: string }) => (
  <div className="rounded-lg bg-accent/30 p-3 text-center">
    <div className="text-2xl font-bold">{value.toLocaleString()}</div>
    <div className="text-xs text-muted-foreground">{label}</div>
  </div>
);

const NamedCounts = ({ title, items }: { title: string; items: NamedCount[] }) =>
  items.length === 0 ? null : (
    <div className="space-y-1.5">
      <h4 className="text-sm font-medium">{title}</h4>
      <div className="flex flex-wrap gap-1.5">
        {items.map((item) => (
          <Badge key={item.name} variant="outline" className="gap-1 text-xs">
            {item.name}
            <span className="text-muted-foreground">{item.count}</span>
          </Badge>
        ))}
      </div>
    </div>
  );

/**
 * "Find your audience": how the recommender sees this band's reach. Counts are aggregated and anonymous.
 */
const AudienceInsightsCard = ({ bandId }: AudienceInsightsCardProps) => {
  const { data, isLoading, error } = useQuery({
    queryKey: ["bandAudience", bandId],
    queryFn: () => getBandAudience(bandId),
    enabled: !!bandId,
    staleTime: 10 * 60 * 1000,
  });

  return (
    <Card className="overflow-hidden">
      <CardHeader className="bg-gradient-to-r from-emerald-900/20 to-transparent">
        <CardTitle className="flex items-center gap-2">
          <Compass className="h-5 w-5" />
          <span>Find Your Audience</span>
        </CardTitle>
      </CardHeader>
      <CardContent className="space-y-4 p-4">
        {isLoading && <Loading />}
        {error && (
          <p className="text-sm text-muted-foreground">
            Audience insights aren&apos;t available right now.
          </p>
        )}
        {data && (
          <>
            <div className="grid grid-cols-2 gap-3 md:grid-cols-4">
              <Stat value={data.followers} label="Followers" />
              <Stat value={data.potentialFans} label="Potential fans" />
              <Stat value={data.timesRecommended} label="Recommended (30 days)" />
              <Stat value={data.positiveReactions} label="Liked or followed" />
            </div>
            <NamedCounts title="Your fans also follow" items={data.fansAlsoFollow} />
            <NamedCounts title="What your fans listen to" items={data.topFanGenres} />
            <NamedCounts title="Where potential fans are" items={data.potentialFanLocations} />
            <p className="text-xs text-muted-foreground">
              Potential fans are listeners who like your genres or follow
              bands your fans follow. TuneSpace recommends you to them.
            </p>
          </>
        )}
      </CardContent>
    </Card>
  );
};

export default AudienceInsightsCard;
