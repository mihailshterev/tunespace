// Minimal typings for Spotify's two official players:
// - Web Playback SDK (https://developer.spotify.com/documentation/web-playback-sdk)
// - iFrame Embed API (https://developer.spotify.com/documentation/embeds)

export type SpotifyUriType =
  | "track"
  | "album"
  | "artist"
  | "playlist"
  | "episode"
  | "show";

export interface PlayableItem {
  uri: string;
  type: SpotifyUriType;
  title?: string;
  subtitle?: string;
  imageUrl?: string;
}

/** Why the Premium SDK player isn't being used; the embed takes over in every case. */
export type SdkUnavailableReason =
  | "not-connected"
  | "missing-scope"
  | "not-premium"
  | "unsupported-browser"
  | "drm-blocked"
  | "error";

export type SdkStatus = "idle" | "loading" | "ready" | "unavailable";

export interface SdkTrack {
  uri: string;
  name: string;
  artists: { name: string; uri: string }[];
  album: { name: string; images: { url: string }[] };
}

export interface SdkPlaybackState {
  paused: boolean;
  position: number;
  duration: number;
  timestamp: number;
  track_window: {
    current_track: SdkTrack | null;
    previous_tracks: SdkTrack[];
    next_tracks: SdkTrack[];
  };
}

interface SdkError {
  message: string;
}

export interface SdkPlayer {
  connect(): Promise<boolean>;
  disconnect(): void;
  activateElement(): Promise<void>;
  togglePlay(): Promise<void>;
  pause(): Promise<void>;
  previousTrack(): Promise<void>;
  nextTrack(): Promise<void>;
  seek(positionMs: number): Promise<void>;
  setVolume(volume: number): Promise<void>;
  getCurrentState(): Promise<SdkPlaybackState | null>;
  addListener(
    event: "ready" | "not_ready",
    cb: (e: { device_id: string }) => void,
  ): boolean;
  addListener(
    event: "player_state_changed",
    cb: (state: SdkPlaybackState | null) => void,
  ): boolean;
  addListener(event: "autoplay_failed", cb: () => void): boolean;
  addListener(
    event:
      | "initialization_error"
      | "authentication_error"
      | "account_error"
      | "playback_error",
    cb: (e: SdkError) => void,
  ): boolean;
}

interface SdkPlayerOptions {
  name: string;
  getOAuthToken: (cb: (token: string) => void) => void;
  volume?: number;
}

export interface EmbedController {
  loadUri(uri: string): void;
  play(): void;
  pause(): void;
  resume(): void;
  togglePlay(): void;
  destroy(): void;
  addListener(
    event: "ready" | "playback_update",
    cb: (e: unknown) => void,
  ): void;
}

export interface IFrameApi {
  createController(
    element: HTMLElement,
    options: { uri: string; width?: string | number; height?: string | number },
    callback: (controller: EmbedController) => void,
  ): void;
}

declare global {
  interface Window {
    Spotify?: { Player: new (options: SdkPlayerOptions) => SdkPlayer };
    onSpotifyWebPlaybackSDKReady?: () => void;
    onSpotifyIframeApiReady?: (api: IFrameApi) => void;
  }
}
