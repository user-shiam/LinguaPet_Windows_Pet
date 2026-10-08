# LinguaPet privacy

LinguaPet translates, looks up words, and synthesizes speech locally using the bundled English and German models. The running app has no online providers, telemetry, accounts, microphone access, automatic model downloads, or saved lookup history. Your lookup text is not sent over the network.

The separate developer setup script downloads engines and language data before packaging. Download hosts receive ordinary connection metadata during that setup. The installed app never calls that script.

Text stays in application and local worker memory until those processes close. Windows paging, crash dumps, and clipboard history are controlled by Windows. Copy replaces the clipboard. Selection capture is invoked explicitly with Ctrl+Alt+L; it simulates Ctrl+C and restores clipboard formats where possible. Protected apps and unusual formats may not work.

Speech is generated as a uniquely named WAV in the Windows temporary folder. Deletion is attempted after playback and cancellation. A crash or access error can leave a temporary file. LinguaPet does not record audio.

See THIRD_PARTY_NOTICES.md for local model and dictionary attribution.
