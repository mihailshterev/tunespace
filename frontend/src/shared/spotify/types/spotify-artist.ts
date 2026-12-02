export default interface SpotifyArtist {
  id: string;
  name: string;
  /** Not returned to Spotify Development Mode apps. */
  popularity?: number | null;
  genres: string[];
  /** Not returned to Spotify Development Mode apps. */
  followers?: {
    total: number;
  } | null;
  images: {
    url: string;
    height: number;
    width: number;
  }[];
}
