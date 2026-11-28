# AGENTS.md — Pawlse Prototype

This document provides context, architecture overview, conventions, and operational guidelines for AI coding agents working on the **Pawlse_Prototype** Unity project.

---

## 1. Project Overview

- **Project Name:** Pawlse_Prototype (*Pawlse: Rescue Hero*)
- **Engine Version:** Unity `6000.5.9f1` (Unity 6)
- **Render Pipeline:** Universal Render Pipeline (URP `17.6.0`) configured for **2D** (`Renderer2D`, `UniversalRenderPipelineAsset`)
- **Genre / Style:** 2D pixel-art side-scrolling animal rescue / interaction prototype
- **Core Loop:** The player navigates a 2D environment, collects dog treats (bones), interacts with NPCs via a typewriter dialogue system, and calms aggressive dogs using collected treats.
- **MCP Integration:** `com.coplaydev.unity-mcp` (MCP for Unity) is installed in `Packages/manifest.json` for editor automation and scene inspection.

---

## 2. Directory Structure

```text
Pawlse_Prototype/
├── Assets/
│   ├── Animations/          # Animator controllers (_PlayerAnim, Dog_BG_19, Dog_BG_Calm) & .anim clips
│   ├── Character/           # Player sprites, character assets, and park background images
│   ├── Envi_/               # Environment tilesets, buildings, trees, and props
│   ├── NPC/                 # Animal/NPC sprites, ScriptableObject dialogue assets, and animators
│   ├── Scenes/              # Active build scenes:
│   │   ├── TitleScreen.unity
│   │   ├── CharacterSelection.unity
│   │   └── GameScreen.unity
│   ├── Scripts/             # Primary C# gameplay, UI, and interaction scripts
│   ├── Settings/            # URP 2D renderer pipeline settings & InputSystem_Actions
│   ├── Sounds/              # Audio clips and SFX
│   ├── TextMesh Pro/        # TMP resources, fonts, and shaders
│   ├── TtilePage/           # Title screen art assets (note folder spelling `TtilePage`)
│   ├── UI/                  # Dialogue box sprites and TitlePage button graphics
│   ├── NPC_DOG.cs           # Root-level NPC dialogue controller implementing IInteractable
│   └── TitleScreen.unity    # Legacy/duplicate scene at root (Build Settings uses Assets/Scenes/TitleScreen.unity)
├── Packages/
│   └── manifest.json        # Unity package dependencies
└── ProjectSettings/         # Unity project settings, tags, and build configuration
```

---

## 3. Architecture & Core Scripts

All scripts currently reside in the global namespace (no `namespace` blocks) and compile into `Assembly-CSharp`.

### Player & Movement
- **`Assets/Scripts/PlayerMovement.cs`**
  - Handles 2D horizontal movement using `Input.GetAxisRaw("Horizontal")` and `transform.Translate`.
  - Flips `SpriteRenderer.flipX` based on horizontal displacement relative to the previous frame (`xPosLastFrame`).
  - Drives the `Animator` boolean parameter `"IsWalking"`.
  - **Requirement:** The player `GameObject` must have the `"Player"` tag for 2D triggers (`OnTriggerEnter2D` / `OnTriggerExit2D`) to detect it.

### Treat & Dog Calming System
- **`Assets/Scripts/TreatCounter.cs`**
  - Singleton (`TreatCounter.Instance`) tracking collected treats.
  - Exposes `AddTreat(int amount)`, `UseTreat()`, and updates a `TMP_Text` UI counter (`"Treats: X"`).
- **`Assets/Scripts/TreatCollectible.cs`**
  - Attached to collectible trigger objects in the scene. Calls `TreatCounter.Instance.AddTreat(treatValue)` when a `"Player"`-tagged `Collider2D` enters, then destroys itself.
- **`Assets/Scripts/DogAggression.cs`**
  - Manages a dog's aggression state (`IsAggressive`) when the `"Player"` enters/exits its `Collider2D` trigger.
  - Drives the `Animator` boolean parameter `"IsAggressive"` and toggles a `warningIndicator` `GameObject`.
  - Exposes `TryCalmDog()` to transition the dog back to a calm state while the player is nearby.
- **`Assets/Scripts/DogTreatInteraction.cs`**
  - Listens for `Input.GetKeyDown(KeyCode.E)` while the player is inside the dog's trigger zone.
  - Checks `DogAggression.IsAggressive`, consumes a treat via `TreatCounter.Instance.UseTreat()`, and calls `DogAggression.TryCalmDog()`.

### Dialogue & Interaction System
- **`Assets/Scripts/IInteractable.cs`**
  - Interface defining `bool CanInteract()` and `void Interact()`.
- **`Assets/Scripts/NPCDialogue.cs`**
  - `ScriptableObject` (`[CreateAssetMenu(fileName = "NewNPCDialogue", menuName = "NPC Dialogue")]`).
  - Stores `NPCname`, `npcPortrait`, `dialogueLines[]`, `autoProgressLines[]`, `autoProgressDelay`, `typingSpeed`, `voiceSound`, and `voicePitch`.
- **`Assets/NPC_DOG.cs`**
  - Implements `IInteractable` to display and advance NPC dialogue on a UI panel (`dialoguePanel`, `TMP_Text dialogue`, `TMP_Text nameText`, `Image portraitImage`) with a coroutine-based typewriter effect (`TypeLine()`).

### Scene & Menu Management
- **`Assets/Scripts/MainMenu.cs`**
  - Handles main menu UI button callbacks: `OnNewGameClicked()`, `OnLoadGameClicked()`, and `OnQuitClicked()`.
  - Uses `PlayerPrefs` keys `"IsLoadingSave"` and `"SaveExists"`, and transitions to `"GameScreen"` via `SceneManager.LoadScene`.
- **Build Scene Order (`ProjectSettings/EditorBuildSettings.asset`):**
  1. `Assets/Scenes/TitleScreen.unity` (index 0)
  2. `Assets/Scenes/CharacterSelection.unity` (index 1)
  3. `Assets/Scenes/GameScreen.unity` (index 2)

---

## 4. Coding Conventions & Guidelines for Agents

1. **Input Handling:**
   - Although `com.unity.inputsystem` is installed in `Packages/manifest.json`, existing gameplay scripts (`PlayerMovement.cs`, `DogTreatInteraction.cs`) use the legacy **`UnityEngine.Input`** API (`Input.GetAxisRaw`, `Input.GetKeyDown`). Keep input consistent with `UnityEngine.Input` unless asked to migrate to the new Input System.
2. **UI Framework:**
   - Use **Unity UI (`UnityEngine.UI`)** and **TextMesh Pro (`TMPro.TMP_Text`)** for all UI text and panels.
3. **2D Physics & Triggers:**
   - Always use 2D physics components (`Collider2D`, `Rigidbody2D`, `OnTriggerEnter2D`, `OnTriggerExit2D`).
   - Verify that player-triggered interactions check `other.CompareTag("Player")`.
4. **Serialization & Inspector Safety:**
   - Prefer `[SerializeField] private` fields with `[Header("...")]` attributes for Inspector-assigned references, and include fallback `GetComponent<T>()` lookups in `Awake()` or `Start()` as well as null checks before dereferencing optional UI or Animator references.
5. **File Placement & Meta Files:**
   - Place new C# scripts inside `Assets/Scripts/`.
   - Never delete or manually corrupt `.meta` files; if moving or renaming assets outside Unity MCP tools, always move the corresponding `.meta` file alongside the asset to preserve GUID references in scenes and prefabs.
   - Note that `Assets/TitleScreen.unity` at the root is a duplicate; the active scene in Build Settings is `Assets/Scenes/TitleScreen.unity`.
6. **Unity MCP Usage:**
   - When the Unity Editor is running with `unityMCP` connected, prefer using Unity MCP tools (`manage_scene`, `manage_gameobject`, `manage_script`, `read_console`, `refresh_unity`) to inspect scene hierarchies, check compiler errors, and wire serialized component references safely.
