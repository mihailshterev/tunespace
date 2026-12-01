import httpClient from "@/shared/api/http-client";
import { SPOTIFY_ENDPOINTS } from "@/shared/utils/constants";
import type { IFrameApi, PlayableItem } from "./types";

const SDK_SRC = "https://sdk.scdn.co/spotify-player.js";
const IFRAME_API_SRC = "https://open.spotify.com/embed/iframe-api/v1";
const WEB_API = "https://api.spotify.com/v1";

export const REQUIRED_SCOPES = [
  "streaming",
  "user-read-playback-state",
  "user-modify-playback-state",
];

const injectScript = (src: string) => {
  if (document.querySelector(`script[src="${src}"]`)) return;
  const script = document.createElement("script");
  script.src = src;
  script.async = true;
  document.body.appendChild(script);
};

let sdkPromise: Promise<void> | null = null;

/** Loads the Web Playback SDK once; resolves when `window.Spotify` exists. */
export const loadPlaybackSdk = (): Promise<void> => {
  if (window.Spotify) return Promise.resolve();
  sdkPromise ??= new Promise<void>((resolve) => {
    window.onSpotifyWebPlaybackSDKReady = () => resolve();
    injectScript(SDK_SRC);
  });
  return sdkPromise;
};

let iframeApiPromise: Promise<IFrameApi> | null = null;

/** Loads the iFrame Embed API once. */
export const loadIframeApi = (): Promise<IFrameApi> => {
  iframeApiPromise ??= new Promise<IFrameApi>((resolve) => {
    window.onSpotifyIframeApiReady = (api) => resolve(api);
    injectScript(IFRAME_API_SRC);
  });
  return iframeApiPromise;
};

interface PlayerTokenResponse {
  accessToken: string;
  expiresIn: number;
  scopes: string[];
}

interface PlayerToken {
  value: string;
  expiresAt: number;
  scopes: string[];
}

let cachedToken: PlayerToken | null = null;
let inflightToken: Promise<PlayerToken> | null = null;

/**
 * Returns a Spotify access token usable from the browser, refreshing via the
 * backend when it's within a minute of expiring. Concurrent callers share one request.
 */
export const getPlayerToken = async (
  forceRefresh = false,
): Promise<PlayerToken> => {
  if (
    !forceRefresh &&
    cachedToken &&
    cachedToken.expiresAt - Date.now() > 60_000
  ) {
    return cachedToken;
  }

  inflightToken ??= httpClient
    .get<PlayerTokenResponse>(SPOTIFY_ENDPOINTS.PLAYER_TOKEN)
    .then(({ data }) => {
      const token: PlayerToken = {
        value: data.accessToken,
        expiresAt: Date.now() + data.expiresIn * 1000,
        scopes: data.scopes,
      };
      cachedToken = token;
      return token;
    })
    .finally(() => {
      inflightToken = null;
    });

  return inflightToken;
};

export const clearPlayerToken = () => {
  cachedToken = null;
};

const webApi = async (path: string, init: RequestInit) => {
  const send = async (token: string) =>
    fetch(`${WEB_API}${path}`, {
      ...init,
      headers: {
        Authorization: `Bearer ${token}`,
        "Content-Type": "application/json",
        ...init.headers,
      },
    });

  let response = await send((await getPlayerToken()).value);
  if (response.status === 401) {
    response = await send((await getPlayerToken(true)).value);
  }

  if (!response.ok && response.status !== 204) {
    let message = `Spotify request failed (${response.status})`;
    try {
      const body = await response.json();
      message = body?.error?.message ?? message;
    } catch {
      // empty body
    }
    throw new Error(message);
  }
};

/** Starts playback of a track or context (album/artist/playlist/show) on the SDK device. */
export const playOnDevice = (deviceId: string, item: PlayableItem) => {
  const body =
    item.type === "track" || item.type === "episode"
      ? { uris: [item.uri] }
      : { context_uri: item.uri };

  return webApi(`/me/player/play?device_id=${encodeURIComponent(deviceId)}`, {
    method: "PUT",
    body: JSON.stringify(body),
  });
};
