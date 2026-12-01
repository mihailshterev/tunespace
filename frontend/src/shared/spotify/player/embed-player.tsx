import { useEffect, useRef } from "react";
import { loadIframeApi } from "./spotify-sdk";
import type { EmbedController, PlayableItem } from "./types";

interface EmbedPlayerProps {
  request: { item: PlayableItem; id: number } | null;
  active: boolean;
}

/**
 * Spotify's official iFrame embed, driven through the iFrame API. Works for
 * everyone: full tracks when the viewer is logged into Spotify in this
 * browser, 30-second previews otherwise. The iframe is created once and
 * reused so switching tracks doesn't reload the widget.
 */
const EmbedPlayer = ({ request, active }: EmbedPlayerProps) => {
  const hostRef = useRef<HTMLDivElement>(null);
  const controllerRef = useRef<Promise<EmbedController> | null>(null);
  const initialUriRef = useRef<string | null>(null);

  useEffect(() => {
    if (!active || !request) return;
    const { uri } = request.item;

    const isFirst = !controllerRef.current;
    controllerRef.current ??= loadIframeApi().then(
      (api) =>
        new Promise<EmbedController>((resolve) => {
          // The API replaces the target element with an iframe, so give it a
          // node React doesn't manage.
          const target = document.createElement("div");
          hostRef.current?.appendChild(target);
          initialUriRef.current = uri;
          api.createController(
            target,
            { uri, width: "100%", height: 80 },
            (controller) => {
              controller.addListener("ready", () => controller.play());
              resolve(controller);
            },
          );
        }),
    );

    controllerRef.current.then((controller) => {
      if (isFirst && initialUriRef.current === uri) return;
      controller.loadUri(uri);
      controller.play();
    });
  }, [request, active]);

  useEffect(() => {
    if (!active) controllerRef.current?.then((c) => c.pause());
  }, [active]);

  useEffect(
    () => () => {
      controllerRef.current?.then((c) => c.destroy());
      controllerRef.current = null;
    },
    [],
  );

  return (
    <div
      ref={hostRef}
      className="w-full overflow-hidden rounded-xl"
      hidden={!active}
    />
  );
};

export default EmbedPlayer;
