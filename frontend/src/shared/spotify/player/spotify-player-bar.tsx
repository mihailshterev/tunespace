import { useEffect, useRef } from "react";
import { X } from "lucide-react";
import { toast } from "sonner";
import { Button } from "@/shared/ui/button";
import useSpotifyErrorHandler from "@/shared/spotify/hooks/useSpotifyErrorHandler";
import { BASE_URL, SPOTIFY_ENDPOINTS } from "@/shared/utils/constants";
import { useSpotifyPlayerStore } from "./player-store";
import { playOnDevice } from "./spotify-sdk";
import useWebPlaybackSdk from "./useWebPlaybackSdk";
import EmbedPlayer from "./embed-player";
import SdkControls from "./sdk-controls";
import type { SdkUnavailableReason } from "./types";

const FALLBACK_HINTS: Partial<Record<SdkUnavailableReason, string>> = {
  "missing-scope":
    "Reconnect Spotify to unlock full-track playback in TuneSpace (Premium).",
  "not-premium":
    "Full in-app playback needs Spotify Premium. Playing through the Spotify embed.",
  "unsupported-browser":
    "This browser can't run the Spotify player. Playing through the Spotify embed.",
  "drm-blocked":
    "Spotify refused full playback in this browser (DRM licence denied). Playing through the Spotify embed.",
};

/**
 * App-wide Spotify player. Premium users get a TuneSpace Connect device
 * (Web Playback SDK) with custom controls; everyone else, and any failed
 * SDK playback, falls back to Spotify's official embed.
 */
const SpotifyPlayerBar = () => {
  const { isSpotifyConnected } = useSpotifyErrorHandler();
  useWebPlaybackSdk(isSpotifyConnected());

  const request = useSpotifyPlayerStore((s) => s.request);
  const mode = useSpotifyPlayerStore((s) => s.mode);
  const sdkStatus = useSpotifyPlayerStore((s) => s.sdkStatus);
  const sdkUnavailableReason = useSpotifyPlayerStore(
    (s) => s.sdkUnavailableReason,
  );
  const sdkPlayer = useSpotifyPlayerStore((s) => s.sdkPlayer);
  const deviceId = useSpotifyPlayerStore((s) => s.deviceId);
  const playback = useSpotifyPlayerStore((s) => s.playback);
  const setMode = useSpotifyPlayerStore((s) => s.setMode);
  const close = useSpotifyPlayerStore((s) => s.close);

  const handledRequestId = useRef<number | null>(null);
  const sdkSettled = sdkStatus !== "loading";

  // Route each play request to the SDK when it's ready, otherwise to the embed.
  // While the SDK is still loading, wait: this re-runs once it settles.
  useEffect(() => {
    if (!request || !sdkSettled || handledRequestId.current === request.id)
      return;
    handledRequestId.current = request.id;

    const { sdkStatus: status, deviceId: id } =
      useSpotifyPlayerStore.getState();
    if (status !== "ready" || !id) {
      setMode("embed");
      return;
    }

    setMode("sdk");
    playOnDevice(id, request.item).catch((e: Error) => {
      toast.warning("Couldn't start Spotify playback here", {
        description: e.message,
      });
      if (useSpotifyPlayerStore.getState().request?.id === request.id)
        setMode("embed");
    });
  }, [request, sdkSettled, setMode]);

  // Surface the bar when playback is transferred to TuneSpace from another device.
  const externallyActive = mode === null && !!playback && !playback.paused;
  const showSdk =
    (mode === "sdk" || externallyActive) && !!sdkPlayer && !!deviceId;
  const showEmbed = mode === "embed";
  const hint =
    showEmbed && sdkUnavailableReason
      ? FALLBACK_HINTS[sdkUnavailableReason]
      : undefined;

  return (
    <div
      className="sticky bottom-0 z-40 mt-auto border-t bg-background/95 px-4 backdrop-blur supports-[backdrop-filter]:bg-background/80"
      style={{ paddingBottom: "env(safe-area-inset-bottom, 0px)" }}
      hidden={!showSdk && !showEmbed}
    >
      <div className="mx-auto flex max-w-6xl items-start gap-2 py-2">
        <div className="min-w-0 flex-1 space-y-1">
          {showSdk && sdkPlayer && (
            <SdkControls player={sdkPlayer} playback={playback} />
          )}
          <EmbedPlayer request={request} active={showEmbed} />
          {hint && (
            <p className="text-xs text-muted-foreground">
              {hint}{" "}
              {sdkUnavailableReason === "missing-scope" && (
                <button
                  type="button"
                  className="font-medium text-primary underline-offset-2 hover:underline"
                  onClick={() =>
                    window.location.assign(
                      `${BASE_URL}/${SPOTIFY_ENDPOINTS.CONNECT}`,
                    )
                  }
                >
                  Reconnect
                </button>
              )}
            </p>
          )}
        </div>
        <Button
          variant="ghost"
          size="icon"
          className="h-8 w-8 shrink-0"
          aria-label="Close player"
          onClick={close}
        >
          <X className="h-4 w-4" />
        </Button>
      </div>
    </div>
  );
};

export default SpotifyPlayerBar;
