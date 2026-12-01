import { create } from "zustand";
import type {
  PlayableItem,
  SdkPlaybackState,
  SdkPlayer,
  SdkStatus,
  SdkUnavailableReason,
} from "./types";

interface PlayerState {
  /** Last item the user asked to play, plus a counter so replaying the same item re-triggers. */
  request: { item: PlayableItem; id: number } | null;
  /** Which player handled the latest request. */
  mode: "sdk" | "embed" | null;

  sdkStatus: SdkStatus;
  sdkUnavailableReason: SdkUnavailableReason | null;
  sdkPlayer: SdkPlayer | null;
  deviceId: string | null;
  playback: SdkPlaybackState | null;

  play: (item: PlayableItem) => void;
  close: () => void;
  setMode: (mode: "sdk" | "embed" | null) => void;
  setSdk: (
    updates: Partial<
      Pick<
        PlayerState,
        | "sdkStatus"
        | "sdkUnavailableReason"
        | "sdkPlayer"
        | "deviceId"
        | "playback"
      >
    >,
  ) => void;
}

export const useSpotifyPlayerStore = create<PlayerState>((set, get) => ({
  request: null,
  mode: null,
  sdkStatus: "idle",
  sdkUnavailableReason: null,
  sdkPlayer: null,
  deviceId: null,
  playback: null,

  play: (item) => {
    // Must run inside the click handler: browsers (Safari, mobile) only let the
    // SDK start audio when its element is activated from a user gesture.
    get()
      .sdkPlayer?.activateElement()
      .catch(() => {});
    set((s) => ({ request: { item, id: (s.request?.id ?? 0) + 1 } }));
  },

  close: () => {
    const { sdkPlayer, playback } = get();
    if (sdkPlayer && playback && !playback.paused) {
      sdkPlayer.togglePlay().catch(() => {});
    }
    set({ request: null, mode: null });
  },

  setMode: (mode) => set({ mode }),
  setSdk: (updates) => set(updates),
}));
