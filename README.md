<div align="center">

# TuneSpace

### _Discover the undiscovered. Connect with the underground._

<img src="https://img.shields.io/badge/.NET-10.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white" alt=".NET 10" />
<img src="https://img.shields.io/badge/Vite-8-646CFF?style=for-the-badge&logo=vite&logoColor=white" alt="Vite 8" />
<img src="https://img.shields.io/badge/React-19-61DAFB?style=for-the-badge&logo=react&logoColor=black" alt="React 19" />
<img src="https://img.shields.io/badge/TypeScript-5.9-3178C6?style=for-the-badge&logo=typescript&logoColor=white" alt="TypeScript" />
<img src="https://img.shields.io/badge/PostgreSQL-16-336791?style=for-the-badge&logo=postgresql&logoColor=white" alt="PostgreSQL" />

---

**For Artists** • Showcase your music • Connect with fans • Manage events & merchandise

**For Listeners** • Discover hidden gems • AI-powered recommendations • Underground music exploration

---

</div>

## Current Limitations

> [!WARNING]
> Two of TuneSpace's main data sources restricted their APIs in 2026, so music discovery currently works with
> reduced capabilities. Recommendations still come from bands on TuneSpace, the local scene (MusicBrainz, Bandcamp),
> fans-also-follow and semantic search, but some personalization and underground discovery features are limited or
> off until replacements are in place.

### Spotify API Limitations

> [!NOTE]
> In February 2026 Spotify introduced significant restrictions on its Web API for apps in Development Mode, which
> TuneSpace uses. As a result, some Spotify-related functionality is limited. See Spotify's
> [migration guide](https://developer.spotify.com/documentation/web-api/tutorials/february-2026-migration-guide)
> for details.

### Last.fm API Limitations

> [!NOTE]
> Since 1 December 2026 Last.fm only allows API access for keys whose owner has a Last.fm Pro subscription
> ([announcement](https://support.last.fm/t/api-keys-will-require-pro-from-1st-december/121030)). Last.fm is
> therefore switched off by default, and the features that depend on it (similar artists, tag charts, listener
> counts, Last.fm account linking and AI suggestions) are unavailable. The integration is kept: set
> `LastFm:Enabled` to `true` with a Pro-backed key to turn it back on.

## What is TuneSpace?

A comprehensive music discovery platform designed to connect **independent underground artists** with **listeners seeking fresh, undiscovered talent**. TuneSpace bridges the gap between emerging musicians and music enthusiasts through intelligent discovery algorithms and vibrant community features.

## Mission

**For Artists:** Provide independent underground artists with a powerful platform to register, showcase their music, and gain exposure to targeted audiences who appreciate emerging talent.

**For Listeners:** Offer music enthusiasts an advanced discovery engine to find hidden gems and underground artists based on their listening preferences and location.

## Key Features

### Artist/Band Management

- **Band Registration & Profiles**: Complete artist profiles with bio, genre classification, location, and cover images
- **Member Management**: Add and manage band members with role assignments
- **Event Management**: Manage music events with venue details and ticketing
- **Merchandise Integration**: Showcase and manage band merchandise
- **YouTube Integration**: Embed music videos and performances

### Intelligent Music Discovery

- **Taste profile from any source**: Spotify, bands you follow, your feedback and the genres you pick, plus a linked
  Last.fm account when Last.fm is enabled. Spotify is optional.
- **Multi-Source Discovery**: MusicBrainz and Bandcamp for your local scene, Bandcamp new releases, "fans also follow"
  collaborative filtering, semantic search with EmbeddingGemma 2, and bands on TuneSpace. Last.fm similar artists and
  tag charts are supported too (Last.fm is currently off, see [Last.fm API Limitations](#lastfm-api-limitations))
- **Underground by design**: a discovery slider lets you choose between familiar and deep-underground picks, and
  mainstream artists are filtered out by listener counts when Last.fm is enabled
- **Local first**: bands from your city or country, and bands with upcoming shows near you, are boosted
- **Explained recommendations**: every pick says why ("Similar to …", "Local to Sofia", "Playing Sofia on 12 Dec")
- **AI curation**: an optional Gemma 4 pass reranks and explains the list. With Last.fm enabled it also suggests a
  few artists, each verified against Last.fm so invented names never reach you
- **Learns from you**: likes, "not for me", clicks, plays and follows adjust your personal scoring weights
- **Find your audience**: anonymous insights for bands about who their music reaches

### Spotify Integration

- **OAuth Authentication**: Secure Spotify account linking
- **In-app Player**: Play music without leaving TuneSpace. Premium accounts get full playback through the Spotify
  Web Playback SDK; everyone else gets Spotify's embed (full tracks when logged into Spotify, previews otherwise)
- **Listening History Analysis**: Analyze recently played tracks, followed artists, and top artists
- **Personalized Recommendations**: Leverage Spotify data for enhanced personalization
- **Profile Synchronization**: Import Spotify profile data and listening statistics

### Social & Community Features

- **Forums System**:
  - Category-based discussions
  - Threaded conversations with nested replies
  - Like/unlike functionality
  - Music and event sharing cards
  - Role-based badges
- **Real-time Chat**:
  - Private messaging between users
  - Band-to-fan direct messaging
  - SignalR-powered real-time communication
- **Band Following**: Follow favorite artists and get updates
- **User Search**: Find and connect with other music enthusiasts

### Location-Based Features

- **Geographic Discovery**: Find local artists and events in your area
- **Venue Mapping**: Interactive maps for event locations using Leaflet
- **IP-based Location Detection**: Automatic location detection for relevant recommendations

### Authentication & Security

- **JWT-based Authentication**: Secure token-based user authentication
- **ASP.NET Core Identity**: Comprehensive user management with roles
- **Admin User Management**: Search users, assign roles, and suspend or restore accounts
- **OAuth Integration**: Spotify external authentication
- **Cookie-based Session Management**: Secure session handling

## Technical Architecture

### Backend (.NET 10)

- **Clean Architecture**: Organized into Core, Application, Infrastructure, and API layers
- **Entity Framework Core**: Database ORM with PostgreSQL support
- **SignalR**: Real-time communication for chat and notifications

### Frontend (Vite + React 19)

- **React 19**: Latest React features, optimised with the React Compiler
- **Vite**: Fast dev server and production bundler
- **React Router**: Client-side routing
- **TypeScript**: Full type safety throughout the application
- **Tailwind CSS**: Utility-first styling with custom design system
- **shadcn/ui**: Modern, accessible component library
- **TanStack Query**: Powerful data fetching and caching
- **React Hook Form**: Efficient form management with validation
- **Leaflet**: Interactive maps for location features
- **Date-fns**: Comprehensive date manipulation

### External Integrations

- **Spotify Web API**: Artist data, user listening history, and authentication
- **Bandcamp API**: Underground artist discovery
- **MusicBrainz API**: Comprehensive music metadata
- **Last.fm API**: Similar artists, tag charts, listener counts and linked listening histories (Last.fm is currently off, see [Last.fm API Limitations](#lastfm-api-limitations))
- **Ollama**: Gemma 4 E2B for AI curation and EmbeddingGemma 2 for semantic search, both running locally
- **Countries API**: Location data for geographical features

## Project Structure

```
TuneSpace/
├── backend/
│   ├── TuneSpace.Api/          # Web API controllers and configuration
│   ├── TuneSpace.AppHost/      # Aspire AppHost: runs Postgres, Ollama, the API and the frontend together
│   ├── TuneSpace.Application/  # Business logic and services
│   ├── TuneSpace.Core/         # Domain entities and interfaces
│   ├── TuneSpace.Infrastructure/ # Data access and external services
│   ├── TuneSpace.ServiceDefaults/ # OpenTelemetry, health checks and service discovery
│   ├── TuneSpace.Tests/        # Unit and integration tests
│   └── TuneSpace.Tests.AppHost/ # AppHost model tests
└── frontend/
    ├── src/
    │   ├── app/                # App shell: routes, layouts, guards, providers, global styles
    │   ├── features/           # One folder per feature (api, components, hooks, types, views)
    │   └── shared/             # Cross-feature code: API client, auth, realtime, Spotify, UI kit, utils
    └── public/                 # Static assets
```

## Getting Started

### Prerequisites

- **Backend**: .NET 10 SDK, PostgreSQL
- **Frontend**: Node.js 24+, pnpm
- **External APIs**: Spotify Developer Account owned by a Spotify Premium user (see [Spotify API Limitations](#spotify-api-limitations))

### Run Everything with Aspire

The Aspire AppHost starts a pgvector PostgreSQL container, an Ollama container for the AI recommendations, the API
and the Vite frontend, and opens the Aspire dashboard with their logs, traces and health. It needs Docker and the [Aspire CLI](https://aspire.dev).

1. Configure the external API credentials once (see step 5 of the backend setup below). The database connection
   string and the JWT secret are provided by the AppHost.
2. From the repository root:
   ```bash
   aspire run
   ```

The API is served at http://localhost:5053 (Swagger at `/swagger`) and the frontend at http://localhost:5173.
Postgres data and the Ollama models (`gemma4:e2b` and `embeddinggemma-2:740m`, pulled on the first run) are kept in
Docker volumes between runs. Recommendations work while the models download; the AI-curated list and semantic search
switch on once they're ready, and a background job embeds all artists then.
Ollama runs on the CPU by default; with an NVIDIA GPU and the NVIDIA container toolkit, enable it with
`dotnet user-secrets set "Ollama:UseGpu" "true" --project backend/TuneSpace.AppHost`.

To run the pieces separately instead, follow the steps below.

### Backend Setup

1. Navigate to the backend directory:
   ```bash
   cd backend
   ```
2. Restore dependencies:
   ```bash
   dotnet restore
   ```
3. Update database connection string in `appsettings.json`
4. Run database migrations:
   ```bash
   dotnet ef database update
   ```
5. Configure Spotify API credentials in user secrets:
   ```bash
   dotnet user-secrets set "Spotify:ClientId" "your-client-id"
   dotnet user-secrets set "Spotify:ClientSecret" "your-client-secret"
   ```
   In the Spotify Developer Dashboard, add `http://127.0.0.1:5053/api/Spotify/callback` as a redirect URI, and add
   every Spotify account that should be able to log in (up to five) under _User Management_.
6. Start the API:
   ```bash
   dotnet run --project TuneSpace.Api
   ```
7. (Optional) Bootstrap the first administrator. Register the account normally, then list its email
   and restart the API; it is promoted to Admin at startup. From then on, admins manage roles and
   suspensions from **Administration → User Management** in the app.
   ```bash
   dotnet user-secrets set "Admin:BootstrapEmails:0" "you@example.com" --project TuneSpace.Api
   ```

### Frontend Setup

1. Navigate to the frontend directory:
   ```bash
   cd frontend
   ```
2. Install dependencies:
   ```bash
   pnpm install
   ```
3. Start the development server (http://localhost:5173):
   ```bash
   pnpm dev
   ```

## Core Discovery Algorithm

The engine lives in `MusicDiscoveryService` and runs in six steps:

### 1. Taste Profile

Weighted seed artists and genres merged from every available signal: Spotify (top 50 artists over ~6 months,
follows, recent plays), a linked Last.fm account (when enabled), followed TuneSpace bands, past likes, learned genre
preferences and genres picked on the page. Artists you already know are remembered so they aren't recommended back; artists you
rejected never come back.

### 2. Candidates

| Source           | What it finds                                                                                      |
| ---------------- | -------------------------------------------------------------------------------------------------- |
| TuneSpace        | Registered bands you don't follow yet, with their next show                                        |
| Fans also follow | Bands followed by fans of your bands; artists liked by listeners who liked what you liked          |
| Similar artists  | Last.fm similar artists for your strongest seeds, with their similarity (off while Last.fm is off) |
| Local scene      | Active artists from your city or country (MusicBrainz; Bandcamp in ~70 supported countries)        |
| Underground      | Bandcamp new releases in your genres, plus deeper pages of Last.fm tag charts when Last.fm is on   |
| Similar sound    | Nearest artists to your taste in EmbeddingGemma 2 vector space (pgvector)                          |

### 3. Enrichment and Filtering

Candidates found by several sources are merged. With Last.fm enabled, external artists are enriched with listener
counts and tags, and anything above the underground limit (250k listeners, down to 50k for adventurous users) is
dropped.

### 4. Scoring

Every candidate is scored on the same features, each 0-1: genre match, similarity to your artists, location,
obscurity, being on TuneSpace, being new on TuneSpace, an upcoming show nearby, fan overlap, semantic similarity, new
release and agreement between sources. The score is a weighted average with per-user weights learned from feedback;
the discovery slider shifts weight between familiarity and obscurity. The boost for being on TuneSpace scales with how
well a band fits your taste, so TuneSpace bands are favoured when they match rather than just for being registered.
Recently shown artists are gently damped (to 80% of their score), recovering over a week.

### 5. AI Curation (optional)

Gemma 4 E2B reranks and explains the top candidates with structured (JSON schema) output. With Last.fm enabled it
may also suggest a few extra artists, which only survive if Last.fm knows them and they're underground enough.

### 6. Selection and Learning

A maximal-marginal-relevance pass keeps the list varied and spreads TuneSpace bands through it (about 30%). Every
recommendation shown is logged with its features; likes, "not for me", clicks, plays and follows update the weights
of the features that produced it. Results are cached for 20 minutes.

## Database Schema

### Core Entities

- **Users**: Identity-based user management with roles
- **Bands**: Artist profiles with metadata and relationships
- **Music Events**: Event management with location and ticketing
- **Forum System**: Categories, threads, posts, and likes
- **Chat System**: Private messaging and band communication
- **Follows**: User-to-band relationship tracking

### Key Relationships

- Users can be members of multiple bands
- Bands can have multiple events and merchandise
- Forum threads support nested post structures
- Chat system supports both user-to-user and band-to-user communication

## Future Roadmap

- **More Streaming Services**: Playback beyond Spotify (e.g. Bandcamp, Apple Music)
- **Advanced Analytics**: Artist performance insights and listener analytics
- **Recommendation Quality Tracking**: Measure like-rates per source and feature, and tune the engine from them
- **Monetization**: Artist promotion tools, ticket selling and premium features

---

**TuneSpace** - _Discover the undiscovered. Connect with the underground._
