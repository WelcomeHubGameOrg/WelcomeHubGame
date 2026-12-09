# 🎮 Metropolia Welcoming Game
Welcome to the **Innovation Project: Software/Game Development** repository! 

This project aims to create an interactive, web-based 2D "Welcoming Game" for new international students at [Metropolia University of Applied Sciences](https://opiskelijan.metropolia.fi/en/guidance-and-support/welcome-hub). 
Through various minigames, new students will explore Finnish student culture in a fun and engaging way!

## 👥 Development Team

Created by the student development team as part of the **Innovation Project: Software/Game Development** at Metropolia University of Applied Sciences:

- **Diana** – [@dianasandu2001](https://github.com/dianasandu2001)
- **Evan** – [@MonoDefine](https://github.com/MonoDefine)
- **Fadak** – [@bbyfxd](https://github.com/bbyfxd)
- **Kerem** – [@Keremc9](https://github.com/Keremc9)
- **Khai** – [@huytru1211](https://github.com/huytru1211)
- **Nikita** – [@Wartne](https://github.com/Wartne)
- **Kim** – [@KimvanSchagen](https://github.com/KimvanSchagen)
- **Manuel** – [@Manu3lll](https://github.com/Manu3lll)
- **Ramon** – [@ramonarv](https://github.com/ramonarv)
- **Robert** – [@Rob2209](https://github.com/Rob2209)

---

## 🌐 Play the Game
- **Live Version:** [Play Metropolia Welcoming Game](https://welcomehubgameorg.github.io/WelcomeHubGame/)
- **System Requirements:** Desktop or laptop browser (Chrome, Firefox, Edge, Safari). Mobile devices and tablets are automatically redirected to a compatibility notice due to WebGL performance and input constraints.


## 🛠 Tech Stack & Architecture
- **Game Engine:** Unity (2D Core, C#) – Target Platform: WebGL
- **Web Frontend:** HTML5, CSS3, Vanilla JS (Landing Page & Desktop Device Check)
- **[Backend API](https://github.com/WelcomeHubGameOrg/Backend):** Node.js, Express, Swagger (OpenAPI), Docker & Docker Compose 
- **Database:** MariaDB / MySQL
- **CI/CD & Hosting:** GitHub Actions (`game-ci/unity-builder`) & GitHub Pages

### 📁 Repository Structure
```text
├── .github/workflows/   # Automated Unity WebGL build & GitHub Pages deployment
├── WelcomeHubGame/      # Main Unity project (Assets, Scenes, ProjectSettings)
└── web/                 # Static landing page (index.html) & mobile device block (inc_device.html)
```

---
## 📋 Project Management via GitHub Projects
### 1. Create a Feature Set for your Minigame
1. Go to GitHub Projects -> Taskboard -> ... (right upper corner) -> Settings -> Feature Set
2. Add your Minigame name to the list of Feature Sets (if not existing already)

### 2. Create Issues/Tasks for your Minigame
1. Add Item
2. Assign Item to your Feature Set
3. Set Issue settings, mandatory fields are: Type, Priority, Size

---

## 🚦 Repository Rules & Workflow

To keep our Unity project stable and avoid merge conflicts, we have strict rules for contributing. **Please read this carefully!**

### 1. Naming Conventions (Branch & Commits)
* **Minigame-Branches:** `minigame/<minigame-name>`
  * *Example:* `minigame/sauna`
* **Suggestion for Minigame Feature branches:** `<type>/<minigame-name>-<description>`
  * *Example:* `feature/sauna-test`
  * *Types:* `feature` (new stuff), `bugfix` (fixing errors), `docs` (documentation), `refactor` (code cleanup)
  * *Create Feature Branches out of the respective Issue*

### 2. How to contribute
Direct pushes to the `main` branch are **blocked**.
1. Pick an issue from the GitHub project view.
2. Create a new branch from `main` (see Naming Conventions).
3. Do your work in Unity and commit regularly.
4. Push your branch to GitHub.
5. Create a **Pull Request (PR)** into the `main` branch.
6. **Wait for a Review:** Your PR must be approved by our Senior Unity Devs (Code Owners) before it can be merged.
7. Once approved and the pipeline is green, hit merge!

---
## 🔄 CI/CD Pipeline & Automated Deployment

Whenever a Pull Request is merged into `main`, the **Unity WebGL Build** GitHub Actions pipeline runs automatically:

1. **Setup & Caching:** The runner frees up disk space, checks out the repository including Git LFS assets, and restores the cached Unity `Library` folder to reduce build times.
2. **Unity WebGL Build:** `game-ci/unity-builder` compiles the `WelcomeHubGame` project for the WebGL target platform.
3. **Build Archiving:** The compiled output is saved as a downloadable `WebGL-Build` artifact on the workflow summary page.
4. **Landing Page & Mobile Redirect:** The pipeline bundles the static start page (`web/`) with the compiled WebGL build and ensures mobile and tablet devices are automatically redirected to `inc_device.html`.
5. **GitHub Pages Deployment:** The final package is automatically deployed to GitHub Pages and goes live at:
   👉 **https://welcomehubgameorg.github.io/WelcomeHubGame/**

### Optional: Running a Build Artifact Locally
If you ever need to inspect or test a build artifact locally:
1. Go to the **Actions** tab on GitHub, open a completed run, and download the `WebGL-Build` ZIP file.
2. Unzip the archive and navigate into the `WebGL/` subfolder containing `index.html`.
3. Start a local WebGL server:
   ```bash
   npm install -g serve-unity
   serve-unity 8080
   ```
4. Open `http://localhost:8080` in a desktop browser.

---
## 🚀 Setup Instructions for Developers

### Prerequisites
1. **Git LFS:** Our repository uses Git Large File Storage for images and sounds. You **must** install [Git LFS](https://docs.github.com/en/repositories/working-with-files/managing-large-files/installing-git-large-file-storage) before cloning!

### Opening the Project in Unity
1. Open **Unity Hub**, click **Add → Add project from disk**, and select the **`WelcomeHubGame/`** subfolder (not the root repository folder).
2. Keep **Decompression Fallback** enabled under *Project Settings → Player → Web → Publishing Settings*, as GitHub Pages does not serve Brotli (`Content-Encoding: br`) headers.

### Handling Git LFS (Large Files)
Since we use LFS for Unity assets, a standard `git pull` might sometimes only fetch file pointers instead of the actual heavy assets. 
* **Download the actual files:** After pulling new changes from a branch, run the following command to ensure all LFS files are downloaded correctly:
  ```bash
  git lfs pull
  ```


