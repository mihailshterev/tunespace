import { useEffect } from "react";
import { toast } from "sonner";
import {
  REQUIRED_SCOPES,
  clearPlayerToken,
  getPlayerToken,
  loadPlaybackSdk,
} from "./spotify-sdk";
import { useSpotifyPlayerStore } from "./player-store";
import type { SdkPlayer, SdkUnavailableReason } from "./types";

/**
 * Registers TuneSpace as a Spotify Connect device via the Web Playback SDK.
 * Only works for Premium accounts that granted the streaming scopes; any other
 * outcome marks the SDK unavailable so the player bar falls back to the embed.
 */
const useWebPlaybackSdk = (enabled: boolean) => {
  const setSdk = useSpotifyPlayerStore((s) => s.setSdk);

  useEffect(() => {
    if (!enabled) {
      setSdk({
        sdkStatus: "unavailable",
        sdkUnavailableReason: "not-connected",
      });
      return;
    }

    let cancelled = false;
    let player: SdkPlayer | null = null;

    const fail = (reason: SdkUnavailableReason) => {
      if (cancelled) return;
      player?.disconnect();
      setSdk({
        sdkStatus: "unavailable",
        sdkUnavailableReason: reason,
        sdkPlayer: null,
        deviceId: null,
        playback: null,
      });
      const { mode, setMode } = useSpotifyPlayerStore.getState();
      if (mode === "sdk") setMode(null);
    };

    const init = async () => {
      setSdk({ sdkStatus: "loading", sdkUnavailableReason: null });

      let scopes: string[];
      try {
        scopes = (await getPlayerToken(true)).scopes;
      } catch {
        return fail("not-connected");
      }
      if (!REQUIRED_SCOPES.every((s) => scopes.includes(s))) {
        return fail("missing-scope");
      }

      await loadPlaybackSdk();
      if (cancelled || !window.Spotify) return;

      player = new window.Spotify.Player({
        name: "TuneSpace Web Player",
        volume: 0.6,
        getOAuthToken: (cb) => {
          getPlayerToken()
            .then((t) => cb(t.value))
            .catch(() => fail("not-connected"));
        },
      });

      player.addListener("ready", ({ device_id }) => {
        if (cancelled) return;
        setSdk({ sdkStatus: "ready", sdkPlayer: player, deviceId: device_id });
      });
      player.addListener("not_ready", () => {
        if (!cancelled) setSdk({ deviceId: null });
      });
      player.addListener("player_state_changed", (state) => {
        if (!cancelled) setSdk({ playback: state });
      });
      player.addListener("initialization_error", () =>
        fail("unsupported-browser"),
      );
      player.addListener("authentication_error", () => {
        clearPlayerToken();
        fail("missing-scope");
      });
      player.addListener("account_error", () => fail("not-premium"));
      player.addListener("playback_error", (e) => {
        console.warn("[Spotify SDK] playback_error:", e.message);
        fallBackToEmbed();
      });
      player.addListener("autoplay_failed", () => {
        console.warn("[Spotify SDK] autoplay_failed");
        toast.warning("Your browser blocked Spotify audio", {
          description: "Press play in the player bar to start it.",
        });
      });

      const connected = await player.connect();
      if (!connected) fail("error");
    };

    // Spotify's DRM licence server can refuse this browser (widevine-license
    // 403): the ~10s unencrypted intro plays, then silence. Nothing on our side
    // can fix that, so stop using the SDK for this session and hand the
    // current request to the embed.
    let fellBack = false;
    const fallBackToEmbed = () => {
      if (cancelled || fellBack) return;
      fellBack = true;
      player?.pause().catch(() => {});
      fail("drm-blocked");

      const { request, setMode } = useSpotifyPlayerStore.getState();
      if (request) setMode("embed");
      toast.warning("Switched to the Spotify embed", {
        description:
          "Spotify refused full playback in this browser (DRM licence denied).",
      });
    };

    // The SDK only emits state on transitions, and can stall silently (audio
    // stops while it still reports "playing"), e.g. when an extension blocks
    // its requests. Poll the real state while playing and flag stalls.
    let lastPosition = -1;
    let stalledPolls = 0;
    let stallReportedFor: string | null = null;

    const poll = window.setInterval(async () => {
      const current = useSpotifyPlayerStore.getState().playback;
      if (!player || cancelled || !current || current.paused) {
        stalledPolls = 0;
        lastPosition = -1;
        return;
      }

      const state = await player.getCurrentState().catch(() => null);
      if (cancelled) return;

      if (!state) {
        // Playback moved to another device.
        setSdk({ playback: { ...current, paused: true } });
        return;
      }
      setSdk({ playback: state });

      const trackUri = state.track_window.current_track?.uri ?? null;
      stalledPolls =
        !state.paused && state.position === lastPosition ? stalledPolls + 1 : 0;
      lastPosition = state.position;

      if (stalledPolls >= 2 && trackUri !== stallReportedFor) {
        stallReportedFor = trackUri;
        console.warn(
          "[Spotify SDK] playback stalled at",
          state.position,
          "ms",
          state,
        );
        fallBackToEmbed();
      }
    }, 2000);

    init().catch(() => fail("error"));

    return () => {
      cancelled = true;
      window.clearInterval(poll);
      player?.disconnect();
      clearPlayerToken();
      setSdk({
        sdkStatus: "idle",
        sdkPlayer: null,
        deviceId: null,
        playback: null,
      });
    };
  }, [enabled, setSdk]);
};

export default useWebPlaybackSdk;
