# Itch Publisher

Open **Tools > Itch Publisher**.

| Setting | Meaning |
|---|---|
| Itch User | The name before `.itch.io` in your address |
| Game | The last part of the game page address |
| Channel | The upload slot on itch.io, `html5` by default |
| Butler Path | Path to the butler program, or empty to search PATH |

**Build & Publish** builds the enabled scenes for WebGL into `Temp/ItchPublisher/WebGL`, then runs:

```
butler push <folder> <user>/<game>:<channel> --userversion <version> --noprogress
```

**Dry run** adds `--dry-run`, so butler lists the files and uploads nothing. It does not need a butler login.

The button stays disabled until everything it needs is in place. The message below it says what is missing.

Help with butler: [installing](https://itch.io/docs/butler/installing.html), [logging in](https://itch.io/docs/butler/login.html), [pushing](https://itch.io/docs/butler/pushing.html).
