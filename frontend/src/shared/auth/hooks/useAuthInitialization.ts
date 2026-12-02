import { useEffect, useState } from "react";
import useAuth from "./useAuth";
import { useAuthStore } from "@/shared/auth/state/auth-store";
import { checkCurrentUser, refreshToken } from "@/shared/auth/api/auth.service";
import { refreshSpotifyToken } from "@/shared/spotify/api/spotify.service";

let initialization: Promise<void> | null = null;
let initializationDone = false;

/**
 * Restores the session from the HTTP-only cookies. Runs once per page load and is shared by every component that
 * needs it, so guards and pages don't each start their own (racing) token refresh.
 */
const restoreSession = async () => {
  const { auth, updateAuth, clearAuth } = useAuthStore.getState();

  if (auth?.accessToken && auth?.username) {
    return;
  }

  try {
    // A 401 here makes the HTTP client refresh the session and retry, so null means there is no session.
    const currentUser = await checkCurrentUser();
    if (!currentUser?.username) {
      clearAuth();
      return;
    }

    const accessToken =
      useAuthStore.getState().auth.accessToken ||
      (await refreshToken()).accessToken;

    updateAuth({
      id: currentUser.id,
      username: currentUser.username,
      email: currentUser.email,
      accessToken,
      role: currentUser.role,
      isExternalProvider: currentUser.isExternalProvider,
    });

    try {
      await refreshSpotifyToken();
    } catch {
      // Spotify is optional; the session works without it.
    }
  } catch (error) {
    console.error("Auth initialization failed:", error);
    clearAuth();
  }
};

const useAuthInitialization = () => {
  const { auth, isLoggingOut } = useAuth();
  const [isInitialized, setIsInitialized] = useState(initializationDone);

  useEffect(() => {
    if (isInitialized) {
      return;
    }

    let isMounted = true;

    initialization ??= restoreSession().finally(() => {
      initializationDone = true;
    });

    initialization.then(() => {
      if (isMounted) {
        setIsInitialized(true);
      }
    });

    return () => {
      isMounted = false;
    };
  }, [isInitialized]);

  return {
    isInitialized,
    isInitializing: !isInitialized || isLoggingOut,
    hasValidAuth: Boolean(auth?.accessToken && auth?.username && !isLoggingOut),
  };
};

export default useAuthInitialization;
