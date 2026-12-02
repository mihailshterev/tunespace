import { Compass, MapPin, SlidersHorizontal, UserCheck } from "lucide-react";
import { Badge } from "@/shared/ui/badge";
import { Button } from "@/shared/ui/button";
import { Card, CardContent } from "@/shared/ui/card";
import { Slider } from "@/shared/ui/slider";
import type { UserPreferences } from "@/features/discovery/types";
import LastFmLink from "./lastfm-link";

interface DiscoveryControlsProps {
  adventurousness: number;
  onAdventurousnessChange: (value: number) => void;
  onAdventurousnessCommit: (value: number) => void;
  includeKnownArtists: boolean;
  onIncludeKnownArtistsChange: (value: boolean) => void;
  useLocation: boolean;
  onUseLocationChange: (value: boolean) => void;
  preferences: UserPreferences | null;
  onEditPreferences: () => void;
  onClearPreferences: () => void;
}

const describeAdventurousness = (value: number) => {
  if (value >= 0.75) return "Surprise me";
  if (value >= 0.5) return "Explore";
  if (value >= 0.25) return "Close to my taste";
  return "Familiar";
};

const Toggle = ({
  checked,
  onChange,
  label,
}: {
  checked: boolean;
  onChange: (value: boolean) => void;
  label: string;
}) => (
  <button
    type="button"
    role="switch"
    aria-checked={checked}
    aria-label={label}
    onClick={() => onChange(!checked)}
    className={`h-5 w-10 rounded-full p-0.5 transition-colors ${checked ? "bg-primary" : "bg-muted"}`}
  >
    <span
      className={`block h-4 w-4 rounded-full bg-white shadow-sm transition-transform ${checked ? "translate-x-5" : ""}`}
    />
  </button>
);

const DiscoveryControls = ({
  adventurousness,
  onAdventurousnessChange,
  onAdventurousnessCommit,
  includeKnownArtists,
  onIncludeKnownArtistsChange,
  useLocation,
  onUseLocationChange,
  preferences,
  onEditPreferences,
  onClearPreferences,
}: DiscoveryControlsProps) => (
  <Card className="mb-6">
    <CardContent className="grid gap-6 p-5 md:grid-cols-2 lg:grid-cols-4">
      <div className="space-y-3 lg:col-span-2">
        <div className="flex items-center justify-between">
          <span className="flex items-center gap-2 text-sm font-medium">
            <Compass className="h-4 w-4 text-primary" />
            Discovery
          </span>
          <Badge variant="secondary">
            {describeAdventurousness(adventurousness)}
          </Badge>
        </div>
        <Slider
          value={[adventurousness]}
          min={0}
          max={1}
          step={0.05}
          onValueChange={(value) => onAdventurousnessChange(value[0])}
          onValueCommit={(value) => onAdventurousnessCommit(value[0])}
          aria-label="How adventurous recommendations should be"
        />
        <div className="flex justify-between text-xs text-muted-foreground">
          <span>Familiar</span>
          <span>Deep underground</span>
        </div>
      </div>

      <div className="space-y-3">
        <label className="flex items-center justify-between gap-3 text-sm">
          <span className="flex items-center gap-2">
            <MapPin className="h-4 w-4 text-primary" />
            Favour my area
          </span>
          <Toggle
            checked={useLocation}
            onChange={onUseLocationChange}
            label="Favour artists from my area"
          />
        </label>
        <label className="flex items-center justify-between gap-3 text-sm">
          <span className="flex items-center gap-2">
            <UserCheck className="h-4 w-4 text-primary" />
            Include artists I know
          </span>
          <Toggle
            checked={includeKnownArtists}
            onChange={onIncludeKnownArtistsChange}
            label="Include artists I already listen to"
          />
        </label>
      </div>

      <div className="space-y-3">
        <div className="flex items-center justify-between gap-2">
          <span className="flex items-center gap-2 text-sm font-medium">
            <SlidersHorizontal className="h-4 w-4 text-primary" />
            Preferences
          </span>
          <div className="flex gap-1">
            <Button size="sm" variant="outline" className="h-7" onClick={onEditPreferences}>
              {preferences ? "Edit" : "Set"}
            </Button>
            {preferences && (
              <Button size="sm" variant="ghost" className="h-7" onClick={onClearPreferences}>
                Clear
              </Button>
            )}
          </div>
        </div>
        {preferences && preferences.genres.length > 0 && (
          <div className="flex flex-wrap gap-1">
            {preferences.genres.slice(0, 5).map((genre) => (
              <Badge key={genre} variant="outline" className="text-xs">
                {genre}
              </Badge>
            ))}
          </div>
        )}
        <LastFmLink compact />
      </div>
    </CardContent>
  </Card>
);

export default DiscoveryControls;
