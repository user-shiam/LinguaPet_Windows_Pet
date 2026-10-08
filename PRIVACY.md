# Privacy information

LinguaPet is a Windows language assistant. Online services are disabled when the app starts. Users must enable them for the current session before a lookup or pronunciation request can be sent.

## Data sent to providers

- MyMemory receives the text and source/target language codes for translation.
- Wiktionary receives individual words and provides dictionary definitions. Free Dictionary API is an English fallback.
- Google receives the pronounced text and language code through an unofficial Google Translate pronunciation endpoint.

Providers receive network metadata such as IP addresses and may retain requests under their policies. LinguaPet cannot control or promise their retention practices. Do not submit confidential text, passwords, or personal records.

Provider information:

- https://mymemory.translated.net/doc/spec.php
- https://translated.com/privacy-policy
- https://foundation.wikimedia.org/wiki/Policy:Privacy_policy
- https://dictionaryapi.dev/
- https://policies.google.com/privacy

## Local behavior

There are no accounts, analytics, advertisements, microphone recording, or saved lookup history in this build. Input and results remain in memory while the app runs. Audio is downloaded to a randomly named MP3 in the Windows temporary directory and deletion is attempted after playback, failure, or cancellation. A crash, forced termination, or file-access error can leave temporary audio behind.

Ctrl+Alt+L simulates Ctrl+C in the active app only when invoked. It copies the selected text into the panel for review and does not automatically send it online. Clipboard restoration is best effort and some formats may not survive. The Copy button intentionally replaces clipboard contents.

Disabling online services cancels ongoing work. It cannot recall requests already transmitted. Consent is not saved across restarts. Close the pet using its right-click Exit command.

## Publication status

This describes the current development build. Before distributing through the Microsoft Store, the publisher must review provider terms, publish a public privacy policy with a real publisher identity and support contact, and ensure the Store disclosures match the shipped version. This repository is not a certification or legal compliance guarantee.
