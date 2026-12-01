import type { PlayableItem, SpotifyUriType } from "./types";

const TYPES: SpotifyUriType[] = [
  "track",
  "album",
  "artist",
  "playlist",
  "episode",
  "show",
];

/**
 * Turns an open.spotify.com URL (`https://open.spotify.com/track/ID?si=…`,
 * including `/intl-xx/` variants) or a `spotify:track:ID` URI into a
 * normalized Spotify URI. Returns null for anything else.
 */
export const parseSpotifyUri = (
  value: string | undefined | null,
): { uri: string; type: SpotifyUriType; id: string } | null => {
  if (!value) return null;

  const uriMatch = value.match(/^spotify:([a-z]+):([A-Za-z0-9]+)$/);
  if (uriMatch && TYPES.includes(uriMatch[1] as SpotifyUriType)) {
    const type = uriMatch[1] as SpotifyUriType;
    return { uri: value, type, id: uriMatch[2] };
  }

  try {
    const url = new URL(value);
    if (url.hostname !== "open.spotify.com") return null;

    const segments = url.pathname
      .split("/")
      .filter((s) => s && !s.startsWith("intl-") && s !== "embed");
    const [type, id] = segments;

    if (
      !TYPES.includes(type as SpotifyUriType) ||
      !/^[A-Za-z0-9]+$/.test(id ?? "")
    ) {
      return null;
    }

    return { uri: `spotify:${type}:${id}`, type: type as SpotifyUriType, id };
  } catch {
    return null;
  }
};

export const toPlayableItem = (
  urlOrUri: string | undefined | null,
  meta: Omit<PlayableItem, "uri" | "type"> = {},
): PlayableItem | null => {
  const parsed = parseSpotifyUri(urlOrUri);
  return parsed ? { uri: parsed.uri, type: parsed.type, ...meta } : null;
};
