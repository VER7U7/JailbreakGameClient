\# 🎮 Jailbreak — Game Client



> Part of project with code name "Jailbreak". Game client part. Date of last update: 12.09.2025.



!\[C%23](https://img.shields.io/badge/C%23-.NET-blue)

!\[Unity](https://img.shields.io/badge/Unity-6.2-black?style=flat-square\&logo=unity)

!\[JailbreakGameServer](https://img.shields.io/badge/JailbreakGameServer-0.0.1-black?style=flat-square)

!\[License](https://img.shields.io/badge/license-MIT-blue?style=flat-square)

!\[Status](https://img.shields.io/badge/status-in%20development-yellow?style=flat-square)



\---



\## 🧠 Architecture Overview



| Technology | Responsibility |

|---|---|

| Unity (Mobile) | Sessions, players, game rules, networking, state management |



Runtime demonstration:

> \[Runtime](https://youtu.be/OO3shuYUTvg)



\---



\## ✨ Features



\- 🔄 Tick-based game loop with deterministic state sync

\- 👥 Multi-session / multi-room support

\- 📊 Built-in metrics and logging



\---



\## 📦 Requirements



\### Unity 

\- Unity \*\*6.2\*\* (headless build)

\- Platform: Android / Windows



\---



\## 🚀 Getting Started



\### 1. Clone the repository



```bash

git clone https://github.com/VER7U7/JailbreakGameClient.git

cd JailbreakGameClient

```



\### 2. Open Unity 



```bash

\# Open the /JailbreakGameClient folder in Unity Editor

```



\### 4. Run

```



Server and client parts need to be started manually.



\---



\## ⚙️ Configuration



The following parameters are currently set:



```yaml

client:

&#x20; port: 5000

&#x20; server\_ip: 127.0.0.1

&#x20; tick\_rate: 64 



logging:

&#x20; level: DEBUG            # DEBUG / INFO / WARN / ERROR

```



\---



\## 📡 Client Integration



The client (Unity game) connects to the Java server via `host:5000` (Can be changed).  



\---



\## 🛣️ Roadmap



\- \[+] Project archived



\---



\## 🤝 Contributing



1\. Project has been archived. Commits wont be accepted.



\---



\## 📄 License



This project is licensed under the \*\*MIT License\*\*.



See the \[LICENSE](LICENSE) file for details.

\---

