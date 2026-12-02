export default interface SpotifyUserInfo {
  username: string;
  /** Not returned to Spotify Development Mode apps. */
  followerCount: number | null;
  profilePicture: string;
  /** Not returned to Spotify Development Mode apps. */
  spotifyPlan: string | null;
}
