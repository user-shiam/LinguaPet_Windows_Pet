# LinguaPet

A small animated vintage typewriter that floats above Windows apps and helps with translation, word meanings, and pronunciation.

## Features

- Compact, draggable typewriter with moving keys and carriage during speech.
- Paper display shows the words being pronounced. Word timing is estimated from playback progress.
- Google Translate voice for the original text and translation, slowed for learning.
- English, German, French, Spanish, Italian, Portuguese, Dutch, Bengali, Hindi, and Arabic.
- MyMemory translation; Wiktionary definitions with an English Free Dictionary API fallback.
- Ctrl+Alt+L copies selected text into the panel for review before sending it online.
- No microphone access, voice typing, analytics, accounts, or saved lookup history.

## Run

1. Install the .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0.
2. Double-click build.bat and open dist/LinguaPet.exe.
3. Click the typewriter. Read Privacy details and enable online lookup and pronunciation for this session.
4. Choose the languages, enter text, and press Translate + explain.
5. Press Original or Hear translation to listen. Google pronunciation needs internet access.

Right-click the typewriter and choose Exit to close it. Exit an older version before opening a new one.

## Limits and privacy

Pronunciation accepts up to 200 characters. Translation accepts up to 500 UTF-8 bytes. Services can be unavailable or rate-limited. Google pronunciation uses an unofficial public endpoint and is not a guaranteed API.

Text and language codes are sent to the service used for the action you request. Providers also receive request metadata, such as your IP address. Avoid confidential text and personal records. Consent resets when the app restarts. Disabling online services cancels active work but cannot recall requests already sent.

Downloaded audio is stored temporarily and deletion is attempted after playback. A crash or file-access error can leave temporary audio. Selection capture simulates Ctrl+C and restores clipboard content where possible; protected apps and unusual clipboard formats may not work. Copy intentionally replaces the clipboard.

Read PRIVACY.md for details and SECURITY.md for security checks and the remaining Store release work. This build is not Microsoft Store certified.

## Development

    dotnet run --project tests/LinguaPet.Checks.csproj -c Release
    dotnet publish LinguaPet.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o dist

The source has no third-party speech or microphone packages. The .gitignore excludes build output, generated executables, temporary audio, and development downloads. The .gitattributes file defines text and binary handling. Publish executable downloads separately from source commits.

## Services

- Translation: https://mymemory.translated.net/doc/spec.php
- English dictionary: https://dictionaryapi.dev/
- Multilingual definitions: https://en.wiktionary.org/ (CC BY-SA; attribution shown with definitions)
- Pronunciation: Google Translate online voice (unofficial public endpoint)

Dictionary definitions are in English; the translation is shown in the selected target language. The app does not perform OCR, listen to speech, or grade pronunciation.
