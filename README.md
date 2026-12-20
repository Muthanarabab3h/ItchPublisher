# Itch Publisher

A Unity Editor tool that builds your project for WebGL and uploads it to itch.io in one click. It uses [butler](https://itch.io/docs/butler/), itch's official command-line tool.

![Filling in the settings, pressing Build & Publish in dry run and reading butler's file list](docs/demo.gif)

## Features

- **Build & Publish** button: WebGL build, then `butler push`, with a live log and the game link at the end.
- **Dry run**: builds and lists the files butler would upload, without uploading anything.
- **Status checks** for butler, its login and the WebGL module, with links to the butler docs.
- The itch build version is your Player Settings version.

## Install

In Unity, open **Window > Package Manager**, choose **+ > Install package from git URL** and paste:

```
https://github.com/Muthanarabab3h/ItchPublisher.git?path=/Packages/com.muthanarebabah.itchpublisher
```

You also need:

1. The **WebGL Build Support** module for your Unity version, from Unity Hub.
2. [butler](https://itch.io/docs/butler/installing.html), on your PATH or anywhere on disk.
3. A butler login. Run `butler login` once in a terminal.
4. A game page on itch.io, with **Kind of project** set to **HTML**.

## Use

1. Open **Tools > Itch Publisher**.
2. Fill in your itch user and game. For `https://studio.itch.io/my-game`, they are `studio` and `my-game`.
3. Leave **Butler Path** empty if butler is on your PATH, or press **Browse**.
4. Keep **Dry run** on for the first try and press **Build & Publish**.
5. Turn **Dry run** off and press **Build & Publish** again to upload.

After the first upload, open the game's edit page on itch.io and turn on **This file will be played in the browser** for the new channel.

**Cancel** stops butler. To stop the build itself, use the Cancel button in Unity's progress window.

## Good to know

- Settings are saved in `ProjectSettings/ItchPublisherSettings.json`. The file holds your itch user, game, channel and butler path, so add it to `.gitignore` if you don't want to share them.
- The tool never reads, stores or logs your itch API key. It only checks that a butler login exists.
- The build goes to the project's `Temp` folder and uses the enabled scenes in your build scene list.
- Unity stays on the WebGL platform after the build. Switch back in **File > Build Profiles** if you need to.

Built with Unity 6000.3.1f1.

## License

[MIT](LICENSE). Made by Muthana Rebabah.
