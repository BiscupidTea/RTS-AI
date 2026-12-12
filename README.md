## About the Project

This repository is a proof of concept focused on building **adaptive, emergent artificial intelligence for RTS games** without coupling the learning logic to the game engine.
The architecture separates **Unity** (used for visualization, scene simulation, and rendering) from an **external, engine-agnostic AI library**, where agents and commanders learn and evolve across **generations over time**, apply **search patterns**, and make spatial decisions backed by **Voronoi diagrams**.

---

## Core Technical Pillars

* **Engine-Agnostic AI Library:** All learning, evaluation, and evolutionary logic lives outside Unity's `MonoBehaviour` lifecycle, enabling fast iteration, reusability, serialization, and decoupled training.
* **Neuroevolution & Generational Learning:** AI agents improve their behavior across multiple generations and time-stepped simulation cycles, evolving neural network weights and parameters through selection.
* **Voronoi Diagrams in RTS:** Used to model territorial control, areas of influence, strategic proximity, sector assignment, and dynamic resource/threat partitioning across the map.
* **Search Patterns:** State-space exploration, path/target search, and tactical alternative evaluation based on real-time match context.
* **Time-Stepped Simulation:** Controlled temporal progression to observe how strategies, territorial expansion, and unit behaviors adapt over generations.

---

## High-Level Architecture

```text
+-------------------------------------------------------+
|                  Unity (Client / View)                |
|  - Rendering, entities, camera, and game state        |
|  - Real-time visualization of units, regions & sim    |
+-------------------------------------------------------+
                            ▲
                            │ State / Actions / Time
                            ▼
+-------------------------------------------------------+
|          External AI Library (Decoupled Core)         |
|  - Neural networks & generational evolution           |
|  - Search patterns & tactical decision-making         |
|  - Voronoi spatial logic & generational memory        |
+-------------------------------------------------------+
