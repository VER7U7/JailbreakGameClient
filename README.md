# 🎮 Jailbreak — Game Client

> Part of the project codenamed **"Jailbreak"** (Game Client). Last updated: 12.09.2025.

![C#](https://img.shields.io/badge/C%23-.NET-blue?style=flat-square&logo=csharp)
![Unity](https://img.shields.io/badge/Unity-6.2-black?style=flat-square&logo=unity)
![JailbreakGameServer](https://img.shields.io/badge/JailbreakGameServer-0.0.1-black?style=flat-square)
![License](https://img.shields.io/badge/license-MIT-blue?style=flat-square)
![Status](https://img.shields.io/badge/status-archived-lightgrey?style=flat-square)

---

## 🧠 Architecture Overview

| Technology | Responsibility |
|---|---|
| Unity | Client-side rendering, input handling, networking, and state synchronization |

**Runtime demonstration:**
> [Watch on YouTube](https://youtu.be/OO3shuYUTvg)

---

## ✨ Features

- 🔄 Tick-based game loop with deterministic state sync
- 👥 Multi-session / multi-room support
- 📊 Built-in metrics and logging

---

## 📦 Requirements

- **Engine:** Unity **6.2**
- **Target Platforms:** Android / Windows

---

## 🚀 Getting Started

### 1. Clone the repository

```bash
git clone [https://github.com/VER7U7/JailbreakGameClient.git](https://github.com/VER7U7/JailbreakGameClient.git)
cd JailbreakGameClient
```

### 2. Open in Unity

Open the `JailbreakGameClient` folder in **Unity Hub / Unity Editor** (version 6.2).

### 3. Run

Start the backend server first, then launch the game client manually from the Unity Editor or a built binary.

---

## ⚙️ Configuration

Default client parameters:

```yaml
client:
  port: 5000
  server_ip: 127.0.0.1
  tick_rate: 64

logging:
  level: DEBUG # DEBUG / INFO / WARN / ERROR
```

---

## 📡 Server Integration

The Unity client connects to the Java authoritative server via `127.0.0.1:5000` by default (configurable in the client settings).

---

## 🛣️ Roadmap

- [x] Project archived

---

## 🤝 Contributing

This project has been archived. Pull requests and commits are no longer accepted.

---

## 📄 License

This project is licensed under the **MIT License**. See the [LICENSE](LICENSE) file for details.