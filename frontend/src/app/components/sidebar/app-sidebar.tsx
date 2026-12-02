import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarSeparator,
} from "@/shared/ui/sidebar";
import {
  Home,
  CalendarDays,
  Newspaper,
  MessageSquare,
  Users,
  DiscAlbum,
  AudioLines,
  ShieldCheck,
} from "lucide-react";
import { Avatar, AvatarFallback, AvatarImage } from "@/shared/ui/avatar";
import useAuth from "@/shared/auth/hooks/useAuth";
import { ROUTES } from "@/shared/utils/constants";
import {
  ADMIN_ROLES,
  BAND_DASHBOARD_ROLES,
  hasRole,
} from "@/shared/auth/permissions";
import { cn } from "@/shared/utils/cn";
import type { ReactNode } from "react";
import { Link, useLocation } from "react-router";

type NavLinkItem = {
  id: number;
  to: string;
  text: string;
  icon: ReactNode;
};

export function AppSidebar() {
  const { pathname } = useLocation();

  const { auth } = useAuth();
  const navigationLinks: NavLinkItem[] = [
    {
      id: 1,
      to: ROUTES.HOME,
      text: "Home",
      icon: <Home className="h-4 w-4" />,
    },
    {
      id: 3,
      to: ROUTES.DISCOVER,
      text: "Discover",
      icon: <AudioLines className="h-4 w-4" />,
    },
  ];

  // Users without a band role can't open the dashboard, so point them at band registration instead.
  const canAccessBandDashboard = hasRole(auth?.role, BAND_DASHBOARD_ROLES);
  const bandDashboardLink: NavLinkItem = {
    id: 4,
    to: canAccessBandDashboard ? ROUTES.BAND_DASHBOARD : ROUTES.BAND_REGISTER,
    text: canAccessBandDashboard ? "Band Dashboard" : "Create Band",
    icon: <DiscAlbum className="h-4 w-4" />,
  };

  const contentLinks: NavLinkItem[] = [
    {
      id: 5,
      to: ROUTES.NEWS,
      text: "News",
      icon: <Newspaper className="h-4 w-4" />,
    },
    {
      id: 6,
      to: ROUTES.EVENTS,
      text: "Events",
      icon: <CalendarDays className="h-4 w-4" />,
    },
    {
      id: 7,
      to: "/forums",
      text: "Forums",
      icon: <Users className="h-4 w-4" />,
    },
    {
      id: 8,
      to: "/messages",
      text: "Messages",
      icon: <MessageSquare className="h-4 w-4" />,
    },
  ];

  const allNavigationLinks = [...navigationLinks, bandDashboardLink];

  const adminLinks: NavLinkItem[] = hasRole(auth?.role, ADMIN_ROLES)
    ? [
        {
          id: 9,
          to: ROUTES.ADMIN_USERS,
          text: "User Management",
          icon: <ShieldCheck className="h-4 w-4" />,
        },
      ]
    : [];

  // Nested pages (e.g. a forum thread) keep their section highlighted.
  const isLinkActive = (to: string) =>
    pathname === to || pathname.startsWith(`${to}/`);

  // The Sidebar root is itself a Tailwind `group`, so these rows use a named
  // group (`group/nav`); a bare `group-hover:` would light up every row whenever
  // the pointer was anywhere over the sidebar.
  const renderNavLinks = (links: NavLinkItem[]) =>
    links.map((link) => {
      const isActive = isLinkActive(link.to);

      return (
        <SidebarMenuItem key={link.id}>
          <SidebarMenuButton
            asChild
            tooltip={link.text}
            isActive={isActive}
            className={cn(
              "group/nav relative rounded-md border border-transparent transition-all duration-300",
              "hover:border-indigo-500/20",
              isActive &&
                "border-indigo-500/20 bg-gradient-to-r from-sidebar-accent to-sidebar-accent/30",
            )}
          >
            <Link to={link.to}>
              <span
                aria-hidden
                className={cn(
                  "absolute inset-y-1.5 left-0 w-1 rounded-full transition-colors duration-300",
                  isActive
                    ? "bg-indigo-500 shadow-[0_0_8px_rgba(99,102,241,0.5)]"
                    : "bg-transparent group-hover/nav:bg-indigo-500/30",
                )}
              />
              <span
                className={cn(
                  "shrink-0 transition-colors duration-300",
                  isActive
                    ? "text-indigo-600 dark:text-indigo-100"
                    : "text-indigo-500/70 group-hover/nav:text-indigo-600 dark:text-indigo-200/80 dark:group-hover/nav:text-indigo-300",
                )}
              >
                {link.icon}
              </span>
              <span>{link.text}</span>
            </Link>
          </SidebarMenuButton>
        </SidebarMenuItem>
      );
    });

  return (
    <Sidebar
      collapsible="icon"
      className="border-r border-indigo-500/20 bg-gradient-to-b from-sidebar-background via-sidebar-background/95 to-sidebar-background shadow-md"
    >
      <SidebarHeader className="px-2 pt-3 pb-1">
        <Link
          to={ROUTES.HOME}
          className="flex items-center gap-2 rounded-lg px-2 py-1.5 text-xl font-semibold tracking-tight transition-colors hover:bg-sidebar-accent group-data-[collapsible=icon]:justify-center group-data-[collapsible=icon]:px-0"
        >
          <Avatar className="h-9 w-9 shrink-0 bg-gradient-to-br from-blue-500 to-purple-600">
            <AvatarImage src="/logo.png" alt="TuneSpace" />
            <AvatarFallback>TS</AvatarFallback>
          </Avatar>
          <span className="truncate group-data-[collapsible=icon]:hidden">
            TuneSpace
          </span>
        </Link>
      </SidebarHeader>
      <SidebarSeparator className="bg-gradient-to-r from-indigo-500/5 via-indigo-500/20 to-indigo-500/5 h-px my-2" />
      <SidebarContent>
        <SidebarGroup className="animate-[fade-in_0.4s_ease_forwards] opacity-0">
          <SidebarGroupLabel className="text-indigo-600/80 font-semibold dark:text-indigo-100/70">
            Music & Management
          </SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>{renderNavLinks(allNavigationLinks)}</SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
        <SidebarSeparator className="bg-indigo-300/10" />
        <SidebarGroup className="animate-[fade-in_0.5s_ease_forwards] opacity-0">
          <SidebarGroupLabel className="text-indigo-600/80 font-semibold dark:text-indigo-100/70">
            Content
          </SidebarGroupLabel>
          <SidebarGroupContent>
            <SidebarMenu>{renderNavLinks(contentLinks)}</SidebarMenu>
          </SidebarGroupContent>
        </SidebarGroup>
        {adminLinks.length > 0 && (
          <>
            <SidebarSeparator className="bg-indigo-300/10" />
            <SidebarGroup className="animate-[fade-in_0.55s_ease_forwards] opacity-0">
              <SidebarGroupLabel className="text-indigo-600/80 font-semibold dark:text-indigo-100/70">
                Administration
              </SidebarGroupLabel>
              <SidebarGroupContent>
                <SidebarMenu>{renderNavLinks(adminLinks)}</SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
          </>
        )}
      </SidebarContent>
    </Sidebar>
  );
}
