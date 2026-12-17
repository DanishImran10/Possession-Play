# 🎬 Possession Play - Movie Edition

### A 1v1 Multiplayer Movie Trivia & Territory Control Game

Possession Play is a real-time multiplayer strategy game where two players compete to conquer territory on a hexagonal grid by correctly identifying movies based on different trivia categories, attributes, and clues.

Players use their movie knowledge strategically to claim tiles, expand their territory, and compete against their opponent to dominate the board.

Built with **Unity and C#**, the project combines multiplayer game development, server-authoritative networking, dedicated game server hosting, cloud-based matchmaking, dynamic puzzle generation, and third-party API integration.

The project also explores production-oriented backend architecture, including Unity Gaming Services, PlayFab Multiplayer Servers, Cloud Code, Remote Config, and automated dedicated server lifecycle management.

---

## 📸 Gameplay Preview

<div align="center">
  <img src="https://github.com/DanishImran10/Possession-Play/blob/main/Images/GridView.PNG" width="40%" />
  <img src="https://github.com/DanishImran10/Possession-Play/blob/main/Images/SearchView.PNG" width="40%" />
</div>

---

## 🎮 Gameplay Overview

The game revolves around a hexagonal grid containing different movie-related challenges. Players compete in a 1v1 match to claim tiles by submitting valid movie answers that satisfy the requirements of each puzzle.

- **1v1 Multiplayer:** Two players compete in a shared, synchronized game session.
- **Territory Control:** Claim hexagonal tiles to expand your territory across the board.
- **Movie Trivia:** Identify movies based on different categories, attributes, and clues.
- **Strategic Gameplay:** Select tiles strategically to expand territory and compete for control of the grid.
- **Dynamic Movie Data:** Movie information is retrieved from the TMDB API rather than relying entirely on static datasets.
- **Turn-Based Competition:** Players take turns making strategic moves, with the server maintaining authoritative control over gameplay progression.

---

## ✨ Features & Technical Highlights

### 🌐 Multiplayer Networking & Server Authority

Implemented using **Unity Netcode for GameObjects (NGO)** with a server-authoritative networking architecture.

- **Server-Authoritative Gameplay:** The dedicated server maintains authority over critical game state, validates player actions, and processes tile claims to ensure consistency across connected clients.
- **RPC Communication:** ServerRpc and ClientRpc communication facilitate client-server interactions, gameplay requests, validation, and synchronized game events.
- **Network Variables:** NetworkVariables synchronize shared game state, allowing connected clients to observe authoritative state changes.
- **Custom Network Serialization:** Custom serializable classes and structs provide structured representations of gameplay and player data for network communication.
- **Player & Turn Management:** Multiplayer systems handle player information, turn progression, scores, and gameplay state.
- **Server-Side Validation:** Critical gameplay operations are processed and validated on the server rather than trusting client-submitted results.

### ☁️ Dedicated Game Server Hosting – PlayFab Multiplayer Servers

Integrated **Microsoft PlayFab Multiplayer Servers (MPS)** to host dedicated Unity game server instances and support remotely hosted multiplayer sessions.

- **Dedicated Linux Game Server:** Configured and built a Linux dedicated server version of the Unity game.
- **Containerized Deployment:** Packages the dedicated server into a Linux Docker container for PlayFab hosting.
- **PlayFab GSDK Integration:** Integrated the PlayFab Game Server SDK (GSDK) to allow dedicated server instances to communicate with the PlayFab Multiplayer Agent.
- **Server Initialization:** Server startup is coordinated through GSDK lifecycle callbacks rather than relying exclusively on the normal Unity application lifecycle.
- **On-Demand Server Allocation:** Dedicated server instances are allocated dynamically for multiplayer matches rather than requiring a permanently running game server.

### 🔎 Unity Gaming Services – Authentication & Matchmaking

**Unity Authentication**

- Persistent player identity using Unity Authentication Player IDs.
- Server-side token verification and identity validation as part of the connection security workflow.

**Unity Matchmaker**

- 1v1 matchmaking configuration for pairing two players.
- Matchmaking ticket creation when a player requests a match.
- Ticket polling to track matchmaking progress and retrieve match assignments.
- Integration with PlayFab hosting to allocate a dedicated server for matched players.
- Retrieval and validation of the assigned server IP address and port before establishing the game connection.

### ⚙️ Cloud Code & Server Allocation

Implemented a Cloud Code-based allocation workflow to bridge Unity Matchmaker and PlayFab Multiplayer Servers.

- **Cloud Code Integration:** Uses Unity Cloud Code to execute trusted backend operations independently of the client.
- **PlayFab Server Allocation:** Communicates with PlayFab Multiplayer Servers to request dedicated server instances for matched players.
- **Client Isolation:** Keeps privileged server allocation operations on the backend instead of exposing administrative PlayFab operations to clients.
- **Matchmaking Integration:** Connects the matchmaking allocation process with the PlayFab hosting infrastructure.

### 🔄 Server Lifecycle & Match Management

- **GSDK Lifecycle Callbacks:** Responds to server activation, shutdown, and agent error events.
- **Server State Management:** Handles the dedicated server lifecycle, including initialization, readiness, active gameplay, and termination.
- **Server Shutdown:** Supports shutting down the dedicated server after its match has concluded, allowing PlayFab to manage server capacity and replacement.
- **Rematch Workflow:** Implements the rematch request flow, coordinating player requests and checking whether the current session can be reused or a new session is required.
- **Client Session Handling:** Coordinates client-side transitions when a match concludes, including returning to the lobby or requesting another match.

### 🎥 TMDB API Integration

Integrated with [The Movie Database (TMDB) API](https://www.themoviedb.org/documentation/api) to retrieve up-to-date movie information and support dynamic gameplay.

- Fetching movie information, metadata, and posters from a third-party REST API.
- Asynchronous API communication to keep gameplay responsive.
- Local poster caching to reduce repeated network requests and improve performance.
- Poster asset management through reusable cache and lease-based resource handling.

### 🏗️ Architecture & Software Design

The project follows a modular, scalable architecture with an emphasis on separation of responsibilities and explicit dependency management.

**Dependency Injection & Initialization**

- Centralized initialization and dependency injection through a single game initialization flow.
- Reduced reliance on tightly coupled components and implicit initialization order.
- Clear ownership of gameplay systems and their dependencies.

**MVC-Inspired Separation of Concerns**

- Separation of gameplay logic, data management, and presentation.
- Controllers coordinate gameplay systems and manage interactions.
- UI and visual components handle presentation independently of core gameplay logic.

**Event-Driven Architecture / Observer Pattern**

- Event-based communication between independent systems.
- UI responds to gameplay state changes through events and observers.

**ScriptableObjects & Data-Driven Design**

- ScriptableObjects used as configurable data containers.
- Separate configuration assets for gameplay, puzzle categories, grid settings, and movie-related data.

**Custom Data Structures**

- Custom classes and structs for representing gameplay and player data.
- Network-compatible data structures for multiplayer communication.
- Purpose-built data containers for puzzle generation, player state, and game configuration.

### 🎨 UI & Visual Systems

- Gameplay UI for player information, scores, turns, and game state.
- Interactive hexagonal tile selection and claiming animation.
- Movie search engine with dynamic searching cards.
- Movie poster presentation and caching.
- Game-over presentation and rematch/lobby interaction flow.

### ⚡ Performance & Resource Management

- Asynchronous API requests and debounced search operations to reduce unnecessary requests.
- Poster caching and reusable resource management.
- Object pooling for frequently reused UI elements.
- Version-based request handling to prevent outdated asynchronous results from overwriting newer ones.
- Dedicated server builds separated from client builds to support headless server execution.

---

## 🛠️ Tech Stack

| Technology | Purpose |
|---|---|
| Unity | Game engine |
| C# | Gameplay and application logic |
| Unity Netcode for GameObjects | Multiplayer networking |
| Unity Authentication | Player identity and authentication |
| Unity Matchmaker | 1v1 matchmaking and ticket management |
| Unity Cloud Code | Trusted backend operations and server allocation |
| PlayFab Multiplayer Servers | Dedicated game server hosting |
| PlayFab GSDK | Game server lifecycle and hosting integration |
| Docker | Linux dedicated server containerization |z
| TMDB API | Dynamic movie data and posters |
| ScriptableObjects | Data containers and configuration |
