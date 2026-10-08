# LinguaPet — offline English and German

A compact animated typewriter for translation, word meanings and pronunciation on Windows x64. The keys move and the paper shows spoken words during playback. No microphone or online fallback.

Select English or German, enter text, then choose **Translate + explain**. **Original** speaks the input; **Hear translation** speaks the result. Click the pet to open its panel. Drag to move it. Select text in another app and press **Ctrl+Alt+L** to load it for review.

English definitions come from local WordNet. German entries show local OpenThesaurus synonyms, not full dictionary definitions. Neural translations can be inaccurate. Inputs support up to 2,000 characters; long sentences are split into model-sized chunks.

## Run

Run `dist-offline/LinguaPet.exe`. Keep `OfflineRuntime`, `offline` and the included notices beside it. This build includes its Python runtime and requires no Python installation or internet connection. First use of each action loads its model and can take a few seconds.

## Build

Requires .NET 8 SDK and Python 3.12+ for developer setup:

```powershell
python offline/setup.py
.\build.bat
```

Setup downloads the portable runtime, two voices, both translation directions and dictionaries. Internet is only needed for this build step. Models and generated outputs are excluded from Git; source and setup scripts are committed. The complete runtime is several hundred MB.

```powershell
dotnet run --project tests/LinguaPet.Checks.csproj
```

Read PRIVACY.md, SECURITY.md and THIRD_PARTY_NOTICES.md. This development build is not Microsoft Store certified; packaging, signing and license review remain before public distribution.
