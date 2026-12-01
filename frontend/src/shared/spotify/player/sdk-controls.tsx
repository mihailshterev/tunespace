import { useEffect, useState } from "react";
import {
  Pause,
  Play,
  SkipBack,
  SkipForward,
  Volume2,
  VolumeX,
} from "lucide-react";
import { FaSpotify } from "react-icons/fa";
import { Button } from "@/shared/ui/button";
import { Slider } from "@/shared/ui/slider";
import type { SdkPlaybackState, SdkPlayer } from "./types";

const formatTime = (ms: number) => {
  const total = Math.max(0, Math.floor(ms / 1000));
  return `${Math.floor(total / 60)}:${String(total % 60).padStart(2, "0")}`;
};

interface SdkControlsProps {
  player: SdkPlayer;
  playback: SdkPlaybackState | null;
}

/** Custom transport controls for the Premium Web Playback SDK device. */
const SdkControls = ({ player, playback }: SdkControlsProps) => {
  const track = playback?.track_window.current_track ?? null;
  const duration = playback?.duration ?? 0;

  const [position, setPosition] = useState(0);
  const [seeking, setSeeking] = useState<number | null>(null);
  const [volume, setVolume] = useState(60);
  const [muted, setMuted] = useState(false);

  // The SDK only reports position on state changes; interpolate between them.
  useEffect(() => {
    if (!playback) return;
    const receivedAt = Date.now();
    const update = () =>
      setPosition(
        Math.min(
          playback.duration,
          playback.position + (playback.paused ? 0 : Date.now() - receivedAt),
        ),
      );
    update();
    if (playback.paused) return;
    const timer = window.setInterval(update, 500);
    return () => window.clearInterval(timer);
  }, [playback]);

  useEffect(() => {
    player.setVolume((muted ? 0 : volume) / 100).catch(() => {});
  }, [player, volume, muted]);

  const shownPosition = seeking ?? position;

  return (
    <div className="flex w-full flex-wrap items-center gap-x-4 gap-y-2">
      <div className="flex min-w-0 flex-1 basis-48 items-center gap-3">
        {track?.album.images[0]?.url ? (
          <img
            src={track.album.images[0].url}
            alt=""
            className="h-12 w-12 shrink-0 rounded-md object-cover"
          />
        ) : (
          <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-md bg-muted">
            <FaSpotify className="h-6 w-6 text-[#1DB954]" />
          </div>
        )}
        <div className="min-w-0">
          <p className="truncate text-sm font-medium">
            {track?.name ?? "Loading…"}
          </p>
          <p className="truncate text-xs text-muted-foreground">
            {track?.artists.map((a) => a.name).join(", ")}
          </p>
        </div>
      </div>

      <div className="flex flex-[2] basis-72 flex-col items-center gap-1">
        <div className="flex items-center gap-1">
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8"
            aria-label="Previous track"
            onClick={() => player.previousTrack()}
          >
            <SkipBack className="h-4 w-4" />
          </Button>
          <Button
            size="icon"
            className="h-9 w-9 rounded-full"
            aria-label={playback?.paused === false ? "Pause" : "Play"}
            onClick={() => player.togglePlay()}
          >
            {playback?.paused === false ? (
              <Pause className="h-4 w-4" />
            ) : (
              <Play className="h-4 w-4" />
            )}
          </Button>
          <Button
            variant="ghost"
            size="icon"
            className="h-8 w-8"
            aria-label="Next track"
            onClick={() => player.nextTrack()}
          >
            <SkipForward className="h-4 w-4" />
          </Button>
        </div>
        <div className="flex w-full items-center gap-2 text-xs tabular-nums text-muted-foreground">
          <span className="w-10 text-right">{formatTime(shownPosition)}</span>
          <Slider
            aria-label="Seek"
            className="flex-1"
            min={0}
            max={Math.max(duration, 1)}
            step={1000}
            value={[shownPosition]}
            onValueChange={([v]) => setSeeking(v)}
            onValueCommit={([v]) => {
              setSeeking(null);
              setPosition(v);
              player.seek(v).catch(() => {});
            }}
          />
          <span className="w-10">{formatTime(duration)}</span>
        </div>
      </div>

      <div className="hidden flex-1 basis-32 items-center justify-end gap-2 md:flex">
        <Button
          variant="ghost"
          size="icon"
          className="h-8 w-8"
          aria-label={muted ? "Unmute" : "Mute"}
          onClick={() => setMuted((m) => !m)}
        >
          {muted || volume === 0 ? (
            <VolumeX className="h-4 w-4" />
          ) : (
            <Volume2 className="h-4 w-4" />
          )}
        </Button>
        <Slider
          aria-label="Volume"
          className="w-24"
          min={0}
          max={100}
          step={1}
          value={[muted ? 0 : volume]}
          onValueChange={([v]) => {
            setMuted(false);
            setVolume(v);
          }}
        />
      </div>
    </div>
  );
};

export default SdkControls;
