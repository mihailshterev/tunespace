import { useState, type FormEvent } from "react";
import { HttpError } from "@/shared/api/http-client";
import { Link2, Loader2, Unlink } from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/shared/ui/button";
import { Input } from "@/shared/ui/input";
import { useDiscoverySettings } from "@/features/discovery/hooks/useDiscovery";

interface LastFmLinkProps {
  compact?: boolean;
}

/**
 * Links a public Last.fm profile. Unlike Spotify this needs no login and has no user limit, so it's the main way
 * to give the recommender your listening history.
 */
const LastFmLink = ({ compact = false }: LastFmLinkProps) => {
  const { settings, linkLastFm, isLinking, unlinkLastFm, isUnlinking } =
    useDiscoverySettings();
  const [username, setUsername] = useState("");

  const handleSubmit = async (event: FormEvent) => {
    event.preventDefault();
    if (!username.trim()) return;

    try {
      const result = await linkLastFm(username.trim());
      toast.success(`Linked Last.fm account ${result.lastFmUsername}`);
      setUsername("");
    } catch (error) {
      const serverMessage =
        error instanceof HttpError && typeof error.response?.data === "string"
          ? error.response.data
          : null;
      toast.error(
        error instanceof HttpError && error.response?.status === 404
          ? "No Last.fm user with that name"
          : serverMessage || "Couldn't reach Last.fm. Try again later.",
      );
    }
  };

  // Hidden while Last.fm is switched off on the server: its API is Pro-only since 1 December 2026.
  if (!settings?.lastFmAvailable) {
    return null;
  }

  if (settings.lastFmUsername) {
    return (
      <div className="flex items-center gap-2 text-sm">
        <span className="text-muted-foreground">Last.fm:</span>
        <a
          href={`https://www.last.fm/user/${encodeURIComponent(settings.lastFmUsername)}`}
          target="_blank"
          rel="noopener noreferrer"
          className="font-medium text-primary hover:underline"
        >
          {settings.lastFmUsername}
        </a>
        <Button
          size="sm"
          variant="ghost"
          className="h-7 px-2"
          onClick={() => unlinkLastFm()}
          disabled={isUnlinking}
          aria-label="Unlink Last.fm"
        >
          <Unlink className="h-3.5 w-3.5" />
        </Button>
      </div>
    );
  }

  return (
    <form onSubmit={handleSubmit} className="flex flex-col gap-2">
      {!compact && (
        <p className="text-sm text-muted-foreground">
          Link your public Last.fm profile so recommendations learn from what
          you actually listen to. No password needed.
        </p>
      )}
      <div className="flex gap-2">
        <Input
          value={username}
          onChange={(e) => setUsername(e.target.value)}
          placeholder="Last.fm username"
          className="h-8"
          aria-label="Last.fm username"
        />
        <Button type="submit" size="sm" disabled={isLinking || !username.trim()}>
          {isLinking ? (
            <Loader2 className="h-4 w-4 animate-spin" />
          ) : (
            <>
              <Link2 className="mr-1.5 h-4 w-4" />
              Link
            </>
          )}
        </Button>
      </div>
    </form>
  );
};

/** Last.fm section for the profile settings; renders nothing while Last.fm is switched off. */
export const LastFmSettingsSection = () => {
  const { settings } = useDiscoverySettings();

  if (!settings?.lastFmAvailable) {
    return null;
  }

  return (
    <div className="mt-6 rounded-xl border border-border bg-card p-5 shadow-lg">
      <h2 className="mb-3 text-xl font-bold text-card-foreground">Last.fm</h2>
      <LastFmLink />
    </div>
  );
};

export default LastFmLink;
