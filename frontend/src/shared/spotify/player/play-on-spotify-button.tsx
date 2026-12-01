import type { ComponentProps, MouseEvent } from "react";
import { Play } from "lucide-react";
import { Button } from "@/shared/ui/button";
import { useSpotifyPlayerStore } from "./player-store";
import { toPlayableItem } from "./spotify-uri";
import type { PlayableItem } from "./types";

type PlayOnSpotifyButtonProps = Omit<
  ComponentProps<typeof Button>,
  "onClick"
> & {
  /** open.spotify.com URL or spotify: URI */
  spotify: string | undefined | null;
  meta?: Omit<PlayableItem, "uri" | "type">;
  label?: string;
};

/** Sends a track/album/artist/playlist to the app-wide Spotify player. Renders nothing for non-Spotify links. */
const PlayOnSpotifyButton = ({
  spotify,
  meta,
  label = "Play",
  size = "sm",
  ...props
}: PlayOnSpotifyButtonProps) => {
  const play = useSpotifyPlayerStore((s) => s.play);
  const item = toPlayableItem(spotify, meta);
  if (!item) return null;

  const handleClick = (e: MouseEvent) => {
    e.stopPropagation();
    e.preventDefault();
    play(item);
  };

  return (
    <Button size={size} onClick={handleClick} {...props}>
      <Play className={label ? "mr-2 h-4 w-4" : "h-4 w-4"} />
      {label}
    </Button>
  );
};

export default PlayOnSpotifyButton;
