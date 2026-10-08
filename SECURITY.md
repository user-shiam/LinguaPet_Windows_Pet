# Security and release status

## Current status

This is a tested development build, not a Microsoft Store certified release or a guarantee of complete safety. The main release blocker is the unofficial Google Translate speech endpoint: permission for production distribution and long-term availability have not been established. Keep credentials out of the desktop app if replacing it with a supported Google Cloud service.

## Implemented protections

- Online requests require explicit consent for the session. Selected text is reviewed before transmission.
- HTTPS uses standard platform certificate validation.
- Translation input is capped at 500 UTF-8 bytes; pronunciation at 200 characters.
- JSON responses are capped at 1 MiB and audio at 2 MiB, with bounded network reads.
- Audio content type and MP3 headers are checked before playback. Text is displayed as plain text, never executed.
- Temporary audio uses random filenames and deletion is attempted on completion, failure, and cancellation.
- The app runs with normal user privileges. It has no microphone access, telemetry, credentials, startup persistence, or saved history.
- Clipboard capture checks the foreground app and avoids restoring over a later clipboard change where detectable.

Clipboard restoration is best effort. Temporary audio can remain after a crash or deletion failure. Providers receive text and request metadata; their retention practices are outside the app's control. Keep Windows and .NET patched.

## Verification

Automated checks cover consent, selection review, cancellation, size limits, malformed audio, exact-match translation fallback, and typewriter animation. Live translation of good morning to guten Morgen and Google German audio playback passed on October 8, 2026. These results do not verify sound on every device or replace independent security testing.

    dotnet run --project tests/LinguaPet.Checks.csproj -c Release

Optional live network/audio check:

    dotnet run --project tests/LinguaPet.Checks.csproj -c Release -- --live-speech

## Before Microsoft Store submission

1. Confirm service distribution rights or replace the unofficial Google endpoint with a supported, licensed integration.
2. Publish a privacy policy and support page containing the real publisher identity and contact. Link them from the app and Store listing. PRIVACY.md describes the implementation; it still needs publisher details before publication.
3. Choose a supported distribution route and add the required package or installer, publisher identity, versioning, signing, installation, and uninstall support. This repository does not yet contain a Store submission package.
4. Run the appropriate certification checks and test on clean Windows devices, high DPI, multiple monitors, muted/wrong audio outputs, failed network requests, busy clipboards, and rapid cancellation/replay.
5. Verify dictionary attribution and license obligations, asset rights, external service disclosures, and Store policies applicable on the submission date.

References:

- https://learn.microsoft.com/en-us/windows/apps/publish/store-policies
- https://learn.microsoft.com/en-us/windows/apps/publish/publish-your-app/msix/app-package-requirements
- https://docs.cloud.google.com/text-to-speech/docs

The policy page reviewed on October 8, 2026 shows version 7.20, effective October 22, 2026. Check the policy applicable to your release date.
