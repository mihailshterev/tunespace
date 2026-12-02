import { useMemo, useState } from "react";
import { Brain, Headphones, Music } from "lucide-react";
import { Badge } from "@/shared/ui/badge";
import { Button } from "@/shared/ui/button";
import { Tabs, TabsContent, TabsList, TabsTrigger } from "@/shared/ui/tabs";
import useAuth from "@/shared/auth/hooks/useAuth";
import type { RecommendationQuery } from "@/features/discovery/api/music-discovery.service";
import DiscoveryControls from "@/features/discovery/components/discovery-controls";
import PreferencesModal from "@/features/discovery/components/preferences-modal";
import RecommendationResults from "@/features/discovery/components/recommendation-results";
import { useDiscoverySettings } from "@/features/discovery/hooks/useDiscovery";
import type { UserPreferences } from "@/features/discovery/types";

const PREFERENCES_KEY = "tuneSpaceManualPreferences";

const loadPreferences = (): UserPreferences | null => {
  try {
    const saved = localStorage.getItem(PREFERENCES_KEY);
    return saved ? (JSON.parse(saved) as UserPreferences) : null;
  } catch {
    return null;
  }
};

const savePreferences = (preferences: UserPreferences | null) => {
  try {
    if (preferences) {
      localStorage.setItem(PREFERENCES_KEY, JSON.stringify(preferences));
    } else {
      localStorage.removeItem(PREFERENCES_KEY);
    }
  } catch {
    // Storage can be unavailable (private mode); preferences then last for the session only.
  }
};

export function DiscoverView() {
  const { isAuthenticated } = useAuth();
  const { settings } = useDiscoverySettings();

  const [activeTab, setActiveTab] = useState("standard");
  const [preferences, setPreferences] = useState<UserPreferences | null>(loadPreferences);
  const [isPreferencesOpen, setIsPreferencesOpen] = useState(false);
  const [includeKnownArtists, setIncludeKnownArtists] = useState(false);
  const [useLocation, setUseLocation] = useState(true);

  // The slider shows the draft while dragging; recommendations reload only when it's released.
  const [draftAdventurousness, setDraftAdventurousness] = useState<number | null>(null);
  const [chosenAdventurousness, setChosenAdventurousness] = useState<number | undefined>(undefined);

  const query = useMemo<Omit<RecommendationQuery, "enhanced">>(
    () => ({
      preferences,
      adventurousness: chosenAdventurousness,
      includeKnownArtists,
      useLocation,
    }),
    [preferences, chosenAdventurousness, includeKnownArtists, useLocation],
  );

  const handlePreferencesSubmit = (next: UserPreferences) => {
    setPreferences(next);
    savePreferences(next);
    setIsPreferencesOpen(false);
  };

  const handleClearPreferences = () => {
    setPreferences(null);
    savePreferences(null);
  };

  return (
    <div className="container mx-auto px-4 py-8">
      <div className="mb-6 flex items-center gap-3">
        <div className="rounded-xl border border-primary/20 bg-primary/10 p-3">
          <Music className="h-6 w-6 text-primary" />
        </div>
        <div>
          <h1 className="bg-gradient-to-r from-primary via-primary/80 to-primary/60 bg-clip-text text-3xl font-bold text-transparent">
            Music Discovery
          </h1>
          <p className="text-muted-foreground">
            Underground artists, your local scene and bands on TuneSpace,
            picked for your taste
          </p>
        </div>
      </div>

      {!isAuthenticated ? (
        <div className="flex flex-col items-center gap-4 rounded-2xl border border-border/50 bg-secondary/20 p-8 text-center">
          <Headphones className="h-8 w-8 text-primary/60" />
          <p className="max-w-md text-sm text-muted-foreground">
            Sign in to get recommendations that learn from your taste, your
            area and the bands you follow.
          </p>
          <Button onClick={() => (window.location.href = "/login")}>
            Sign in
          </Button>
        </div>
      ) : (
        <>
          <DiscoveryControls
            adventurousness={draftAdventurousness ?? chosenAdventurousness ?? settings?.adventurousness ?? 0.5}
            onAdventurousnessChange={setDraftAdventurousness}
            onAdventurousnessCommit={(value) => {
              setDraftAdventurousness(null);
              setChosenAdventurousness(value);
            }}
            includeKnownArtists={includeKnownArtists}
            onIncludeKnownArtistsChange={setIncludeKnownArtists}
            useLocation={useLocation}
            onUseLocationChange={setUseLocation}
            preferences={preferences}
            onEditPreferences={() => setIsPreferencesOpen(true)}
            onClearPreferences={handleClearPreferences}
          />

          <Tabs value={activeTab} onValueChange={setActiveTab} className="w-full">
            <TabsList className="grid w-full grid-cols-2">
              <TabsTrigger value="standard" className="flex items-center gap-2">
                <Music className="h-4 w-4" />
                For you
              </TabsTrigger>
              <TabsTrigger value="enhanced" className="flex items-center gap-2">
                <Brain className="h-4 w-4" />
                AI-curated
                <Badge variant="secondary" className="text-xs text-primary">
                  Slower
                </Badge>
              </TabsTrigger>
            </TabsList>

            <TabsContent value="standard">
              <RecommendationResults
                query={{ ...query, enhanced: false }}
                onSetPreferences={() => setIsPreferencesOpen(true)}
              />
            </TabsContent>
            <TabsContent value="enhanced">
              <RecommendationResults
                query={{ ...query, enhanced: true }}
                onSetPreferences={() => setIsPreferencesOpen(true)}
              />
            </TabsContent>
          </Tabs>
        </>
      )}

      <PreferencesModal
        isOpen={isPreferencesOpen}
        onClose={() => setIsPreferencesOpen(false)}
        onSubmit={handlePreferencesSubmit}
        initialPreferences={preferences}
      />
    </div>
  );
}
