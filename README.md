# Xorin — AI Co-Developer for Unity

Xorin is an AI co-developer that lives inside the Unity Editor. Chat with it about your project, and it can read and edit your scripts, scenes, prefabs and assets, plan multi-step changes, generate 3D models and images, and profile your game at runtime. Every change it makes can be reviewed and undone.

Built by Lysto · [xorin.ai](https://xorin.ai) · [Docs](https://xorin.ai/docs/)

**Current version:** 2.2.3

![Xorin docked in the Unity Editor after creating a rotating cube in Agent mode](Documentation~/xorin-window.png)

---

## Requirements

|             |                                                                                                                  |
| ----------- | ---------------------------------------------------------------------------------------------------------------- |
| **Unity**   | 2022.3 or newer                                                                                                  |
| **macOS**   | macOS 11 or newer on Apple Silicon, running the Apple Silicon Unity Editor. Intel Macs and the Intel Editor under Rosetta are not supported. |
| **Windows** | 64-bit (x86_64), with the latest [Microsoft Visual C++ Redistributable (x64)](https://learn.microsoft.com/cpp/windows/latest-supported-vc-redist) |
| **Linux**   | Not supported                                                                                                    |

On an unsupported platform, Xorin shows a message in its window and does not load its native library.

These dependencies are installed automatically:

- `com.unity.ugui` 1.0.0
- `com.unity.nuget.newtonsoft-json` 3.2.1

---

## Installation

### Via Package Manager (Git URL)

1. Open **Window → Package Manager**.
2. Click **+ → Add package from git URL…**
3. Enter:

   ```
   https://github.com/lysto-gg/xorin-dist.git
   ```

### Via `manifest.json`

Add this line to `Packages/manifest.json`:

```json
{
  "dependencies": {
    "com.xorin.brain": "https://github.com/lysto-gg/xorin-dist.git"
  }
}
```

---

## Getting started

1. Open the chat window: **Xorin → Chat** (`Ctrl+Shift+X` / `Cmd+Shift+X`).
2. Sign in with your Unity ID when prompted, or switch to **Bring Your Own Keys** in Settings.
3. **Save your scene.** Xorin needs a saved scene before it changes anything, so its changes can be undone.
4. Type a request and press Send.

### Plans and billing

Choose how to pay in **Xorin → Settings → Billing**:

- **Xorin account.** Sign in and use Xorin's hosted models. New accounts get **$40 of free credits** to start. **Xorin Pro** is $25/month and includes $25 of credits every month. You can top up at any time on Pro and cancel at any time. Your balance is shown in the chat header.
- **Bring Your Own Keys.** Enter your own provider API keys in Settings. No Xorin sign-in is needed, and model usage is billed by your provider, not by Xorin. Add a key for each provider whose models you want to use. A model fails to run if its provider's key is missing.

  | Key                  | Used for                                                                 |
  | -------------------- | ------------------------------------------------------------------------ |
  | Anthropic            | Claude models                                                            |
  | OpenAI               | GPT models                                                               |
  | Google (Gemini)      | Gemini models                                                            |
  | Search (Google/Bing) | Searching Unity forums and documentation. Without it, this search is off. |

  The newest models, the Thinking (reasoning effort) controls, and all 3D, image and audio generation are available only with a Xorin account.

Each request pauses at **$5** of spend and asks before continuing.

---

## Using Xorin

### Menu

| Menu item                             | What it does                                                                 |
| ------------------------------------- | ---------------------------------------------------------------------------- |
| **Xorin → Chat** (`Ctrl/Cmd+Shift+X`) | Opens the chat window                                                        |
| **Xorin → Memory**                    | Project rules that Xorin follows in every request                            |
| **Xorin → Settings**                  | Billing, account, API keys, Strategy model, usage stats, chat transcripts   |
| **Xorin → Run Performance Analysis**  | Enters Play Mode (if needed) and starts profiling your game                  |
| **Xorin → Stop Performance Analysis** | Stops the capture, exits Play Mode and posts a report in the chat            |

### Modes

Choose a mode in the chat box. Xorin remembers your last choice.

| Mode                | What it does                                                                                                   |
| ------------------- | -------------------------------------------------------------------------------------------------------------- |
| **Ask**             | Answers questions. Changes nothing.                                                                            |
| **Plan** (default)  | Shows a step-by-step plan and waits for your OK before making changes. You can edit, reorder or remove steps and add notes. |
| **Agent**           | Makes the changes right away.                                                                                  |

### Reviewing changes

Before each request that changes your project, Xorin saves a checkpoint. When it finishes, you can **View changes**, **Keep changes** or **Undo changes**. Turn on **Auto-keep** in the chat box to keep changes without being asked. Plans still wait for your OK.

### Giving Xorin context

- **@ mention** or **drag and drop** scripts, prefabs, scenes, materials, folders or GameObjects into the chat box.
- Use the **+** button to attach an image or capture the Scene or Game view.

### Models

- Pick the chat model in the chat box. Each chat keeps its own choice.
- In **Settings → Strategy**, choose a separate Strategy model for planning and complex decisions, and how hard it thinks (**Thinking**: Faster, Default or Deeper). Deeper thinks longer and uses more credits.
- Each reply shows what it cost and how long it took.

### Memory

**Xorin → Memory** holds project rules you write yourself, such as coding conventions, folder layout or which input system you use. They are sent with every request in this project. Rules are saved in `.xorin/rules.md` in your project (up to about 1,600 words), so you can commit them for your team. Xorin also reads an `AGENTS.md` file if your project has one.

### History and feedback

- Reopen, rename or delete earlier chats from the **History** button.
- Rate any reply with 👍 / 👎, or use **Report** to send us a bug report with diagnostics.

### What you can ask

- _"Create an enemy prefab with a NavMeshAgent that patrols between waypoints."_
- _"Why does my player jitter when the camera follows it?"_
- _"Make all the props in Assets/Props addressable and put them in a Props group."_
- _"Run a performance analysis on this scene and tell me what's causing the frame drops."_
- _"Generate a 3D model of a wooden crate and make a prefab from it."_ (Xorin account only)

---

## Optional integrations

Xorin turns these on automatically when the matching Unity package is installed. No setup is needed.

**Addressables** (`com.unity.addressables` 1.19.0 or newer)
Xorin can inspect and initialize your Addressables setup, create groups and set the default group, make assets addressable, move or remove entries, add and remove labels, assign `AssetReference` fields, check that the keys your code uses exist, build Addressables content, and load Addressable scenes while testing.

**Input System** (`com.unity.inputsystem` 1.0.0 or newer)
When Xorin tests your game in Play Mode, it can send simulated keyboard and mouse input that your scripts and UI receive. During performance analysis it records player input activity. This requires **Project Settings → Player → Active Input Handling** to include the new Input System.

---

## Privacy and data

**What is sent.** To answer a request, Xorin sends relevant project context, such as script contents, scene and asset data, attachments and your messages, to the model:

- with a **Xorin account**, through Xorin's servers;
- with **Bring Your Own Keys**, directly to Anthropic, OpenAI or Google. 3D, image and audio generation always go through Xorin's servers.

**Usage data.** While you are signed in to a Xorin account, Xorin sends usage events (requests, tool use, Keep/Undo choices and ratings) to its servers for billing and analytics. The **Send usage stats** setting controls local usage logging on your computer.

**What is stored on your computer.**

| Data                       | Where                                                                       |
| -------------------------- | --------------------------------------------------------------------------- |
| Your API keys              | Unity Editor preferences on this computer (not encrypted)                   |
| Xorin sign-in              | macOS Keychain, or an encrypted file on Windows                             |
| Chat history and logs      | `~/.xorin/`                                                                 |
| Checkpoints for Undo       | `Library/XorinCheckpoints` in your project                                  |
| Project rules (Memory)     | `.xorin/rules.md` in your project                                           |

Never paste API keys into chats, project files or screenshots. Rotate any key that has been exposed.

See the [Privacy Policy](https://lysto.gg/policies/privacy) for details.

---

## Troubleshooting

**"Xorin's native library couldn't be loaded"**
Reinstall the Xorin package and restart Unity. On Windows, also install the latest Microsoft Visual C++ Redistributable (x64).

**Xorin says this computer or Editor isn't supported**
On a Mac, make sure you are running the **Apple Silicon** build of the Unity Editor, not the Intel build under Rosetta. Intel Macs and Linux are not supported.

**"This scene isn't saved yet"**
Click **Save scene…** on the notice. In Play Mode with unsaved changes, stop Play Mode first. Ask mode works without saving.

**"Sign in to Xorin to send this message"**
You are using a Xorin account but aren't signed in. Click **Sign in…** on the notice, and your message is sent once you have signed in. To use your own keys instead, switch to **Bring Your Own Keys** in Settings.

**Out of credits**
Click **Get Pro or add credits…** on the error, or open the credit balance menu in the chat header. With your own keys, add credits with your AI provider.

**Duplicate assembly errors (`Microsoft.CodeAnalysis`, `System.Collections.Immutable`, `System.Memory`, …)**
Xorin bundles Roslyn and its `System.*` dependencies under `Plugins/CodeAnalysis`. If another package ships the same DLLs, Unity reports duplicates. Remove the duplicate copy from the other package, or contact us.

**Newtonsoft.Json conflicts**
Make sure only one copy of `Newtonsoft.Json.dll` is in the project, ideally from `com.unity.nuget.newtonsoft-json`.

---

## Changelog

See the [Xorin changelog](https://xorin.ai/docs/changelog.html) for what changed in each version.

## Support

- Email: [xorin@lysto.io](mailto:xorin@lysto.io)
- Bugs and feature requests: [xorin@lysto.io](mailto:xorin@lysto.io), or use **Report** on any reply in Xorin.

## License

Xorin is proprietary software. Use of this package is subject to the [Terms of Service](https://lysto.gg/policies/terms).

Copyright © Lysto. All rights reserved.
