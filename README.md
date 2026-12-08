# The Undelivered

*The Undelivered* is a first-person narrative game made by a five-person team at Carnegie Mellon University's Entertainment Technology Center in Fall 2026. You play as postal clerk Bodhi, who takes up Emilia's unfinished deliveries. The story leads from the post office through a neighborhood to a ferry terminal, where your choice determines which epilogue plays back at the post office. [Project website](https://projects.etc.cmu.edu/im-possible/)

![Bodhi stamps and sorts a letter before the game transitions into an in-engine cinematic](media/post-office-gameplay.gif)

## Key Technologies

- **Unity 6.3, C#, and URP** power first-person navigation, mail inspection, and stamp-and-sort gameplay.
- **Unity Timeline and VideoPlayer** connect playable sequences, in-engine cinematics, and prerecorded cutscenes.
- **Shared session state** carries delivery progress and the final choice across scene loads so the post office can play the matching epilogue.
- **Unity Audio Mixer and TextMesh Pro** support dialogue, sound cues, and localized interface text. [Engineering notes](docs/engineering-notes.md)

## Run Locally

Install Git, Git LFS, and Unity Hub. Use Unity Hub to install **Unity 6000.3.23f1**, then sign in to GitHub with an account that can access this repository.

```bash
git lfs install
git clone --no-checkout https://github.com/Wan9hLin/the-undelivered.git
cd the-undelivered
git checkout main
git lfs pull
```

1. In Unity Hub, choose **Add project from disk** and select the `I'mPossible` folder inside the clone. The first import needs internet access to resolve packages.
2. Open `Assets/Scenes/PostOffice.unity`, enter Play Mode, and click **Play** on the game's start screen.

For a standalone Windows build, open **File > Build Profiles**, select **Windows x64**, and choose **Build And Run**.

## Team

- **Henry Wang** — Post office gameplay and systems integration
- **Kexiang Shuai** — Neighborhood gameplay, delivery quests, and ferry chapter
- **Felix Choi** — Narrative, UI/UX, and in-engine cinematics
- **Ivy Hu** — Art and environments
- **Zhimiao Sun** — Production, sound, and video
