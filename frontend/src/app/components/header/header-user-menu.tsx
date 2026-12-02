import { ChevronDown, LogOut, User } from "lucide-react";
import { Link } from "react-router";
import { Avatar, AvatarFallback, AvatarImage } from "@/shared/ui/avatar";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuLabel,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/shared/ui/dropdown-menu";
import useAuth from "@/shared/auth/hooks/useAuth";
import useLogout from "@/shared/auth/hooks/useLogout";
import useProfileData from "@/features/profile/hooks/useProfileData";
import { ROUTES } from "@/shared/utils/constants";

const HeaderUserMenu = () => {
  const { auth } = useAuth();
  const { logout } = useLogout();

  const { profile } = useProfileData(
    auth?.username || "",
    auth?.username || "",
  );

  const userInitials = auth?.username
    ? auth.username.substring(0, 2).toUpperCase()
    : "TS";

  const handleLogout = async () => {
    try {
      await logout();
    } catch (error) {
      console.error("Logout failed:", error);
    }
  };

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button
          type="button"
          className="flex items-center gap-2 rounded-full py-1 pl-1 pr-2 text-sm font-normal tracking-normal transition-colors hover:bg-accent focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-indigo-500/50"
          aria-label="Open user menu"
        >
          <Avatar className="h-8 w-8 border border-indigo-500/30">
            <AvatarImage
              src={
                profile?.profilePicture
                  ? `data:image/png;base64,${profile.profilePicture}`
                  : undefined
              }
              className="object-cover"
              alt={auth?.username || "User"}
            />
            <AvatarFallback className="text-xs">{userInitials}</AvatarFallback>
          </Avatar>
          <span className="hidden max-w-[10rem] truncate md:inline">
            {auth?.username}
          </span>
          <ChevronDown className="h-4 w-4 text-muted-foreground" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-52">
        <DropdownMenuLabel className="font-normal">
          <div className="truncate text-sm font-medium">{auth?.username}</div>
          <div className="truncate text-xs text-muted-foreground">
            {auth?.role || "User"}
          </div>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild className="cursor-pointer">
          <Link to={`${ROUTES.PROFILE}/${auth?.username}`}>
            <User className="mr-2 h-4 w-4" />
            Profile
          </Link>
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem
          onClick={handleLogout}
          className="cursor-pointer text-red-600 focus:text-red-700 dark:text-red-400 dark:focus:text-red-300"
        >
          <LogOut className="mr-2 h-4 w-4" />
          Log Out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
};

export default HeaderUserMenu;
