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

- **AI-Powered Recommendations**: Advanced recommendation engine using multiple algorithms:
  - Standard RAG (Retrieval Augmented Generation) AI
  - Enhanced AI with adaptive learning
  - Collaborative filtering based on user similarity
  - Location-based discovery
- **Multi-Source Discovery**: Integrates with:
  - Spotify API
  - Bandcamp API
  - MusicBrainz
  - Last.fm
- **Hipster & Underground Search**: Specialized algorithms to find emerging and lesser-known artists
- **Genre Analysis**: Automatic genre enrichment based on listening history

### Spotify Integration

- **OAuth Authentication**: Secure Spotify account linking
- **Listening History Analysis**: Analyze recently played tracks, followed artists, and top artists
- **Personalized Recommendations**: Leverage Spotify data for enhanced personalization
- **Profile Synchronization**: Import Spotify profile data and listening statistics

### Spotify API Limitations

> [!NOTE]
> In February 2026 Spotify introduced significant restrictions on its Web API for apps in Development Mode, which
> TuneSpace uses. As a result, some Spotify-related functionality is limited. See Spotify's
> [migration guide](https://developer.spotify.com/documentation/web-api/tutorials/february-2026-migration-guide)
> for details.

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
- **Last.fm API**: Similar artists and enhanced metadata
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
Postgres data and the Ollama model (`gemma3:1b`, pulled on the first run) are kept in Docker volumes between runs.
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

TuneSpace employs a sophisticated multi-stage recommendation engine:

### 1. Data Collection

- Spotify listening history (recently played, followed artists, top artists)
- User location and preferences
- Genre analysis and enrichment

### 2. Multi-Source Aggregation

- **Local Artists**: MusicBrainz + Bandcamp by location
- **Registered Bands**: Internal database with enhanced metadata
- **Underground Discovery**: Spotify search with specialized queries
- **AI Recommendations**: RAG or Enhanced AI with confidence scoring
- **Collaborative Filtering**: User similarity matching

### 3. Data Enrichment

- Last.fm integration for similar artists and metadata
- Genre classification and expansion
- Listener-count (Last.fm) and relevance scoring

### 4. Adaptive Scoring

- Machine learning-based scoring with user feedback
- Confidence boosting for high-quality matches
- Location-based relevance adjustments
- Diversity algorithms to prevent echo chambers

### 5. Final Processing

- Deduplication and cooldown management
- Relevance ranking and recommendation limits
- Real-time caching for performance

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

- **Music Streaming**: Direct music playback integration
- **Advanced Analytics**: Artist performance insights and listener analytics
- **Recommendation Learning**: Enhanced machine learning with user feedback loops
- **Monetization**: Artist promotion tools, ticket selling and premium features

---

**TuneSpace** - _Discover the undiscovered. Connect with the underground._
