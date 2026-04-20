# Unity Mobile Systems & Mechanics

Welcome to my portfolio repository. This repository contains selected C# scripts from my recent mobile game projects, showcasing my approach to writing clean, optimized, and scalable code for the Unity Engine (including 6000.x branch).

My core focus as a developer is performance, modular architecture, and commercial viability.

## 📌 Featured Scripts

### 1. `PathGenerator.cs` (Performance & Procedural Generation)
A highly optimized procedural level generator designed for endless runner mechanics.
* **Object Pooling:** Utilizes Unity's native `UnityEngine.Pool` to handle constant spawning and despawning of path tiles, obstacles, and collectibles, ensuring zero garbage collection spikes during gameplay.
* **Dynamic Logic:** Includes algorithms for path splitting (risk vs. reward paths) and automatic safe-zone generation.

### 2. `PowerUpSystem.cs` (Event-Driven Architecture)
A robust and scalable system for managing temporary player buffs (e.g., Shields, Magnets, Slow-Motion).
* **Observer Pattern:** Built on an Event-Driven Architecture (`Action<PowerUpType>`) to completely decouple the power-up logic from the UI and player controllers.
* **Scalability:** Easy to expand with new power-ups without modifying the core system, utilizing Dictionaries for efficient timer tracking.

### 3. `SecurePrefs.cs` (Data Security & Economy Protection)
A custom save system designed to protect the game's commercial economy (In-App Purchases, premium currency).
* **Encryption:** Implements XOR encryption and Base64 encoding to secure sensitive player data (like High Scores and Total Diamonds) against casual tampering and memory editing.
* **F2P Ready:** Essential for free-to-play mobile games where protecting the virtual economy is critical.

## 🛠️ Tech Stack & Skills
* **Engine:** Unity (C#)
* **Architecture:** Event-Driven, Singleton, Object Pooling
* **UI/UX:** Figma to Unity integration
* **Commercial:** Monetization integration, IAP protection, strict adherence to clean code standards.

---
*Feel free to explore the code. If you have any questions about these implementations, please reach out!*
