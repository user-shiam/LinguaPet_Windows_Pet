# Security and release status

The offline app has no HTTP client, provider endpoints, listener, telemetry, microphone access or online fallback. The Python worker disables Python socket creation and uses explicitly located local models. This is defense in depth, not an OS sandbox for native dependencies.

The WPF app starts a fixed bundled executable with shell execution disabled. Text travels through redirected standard input as JSON; it is never a command argument. Inputs are limited to 2,000 characters; responses are bounded. Cancellation and timeouts terminate local inference processes. Speech files use random names and are deleted after playback where possible. The app runs as the current user without administrator rights.

The developer setup script downloads official upstream artifacts over HTTPS, rejects archive path traversal and symlinks, records SHA-256 digests, and pins engine versions. Digests recorded after downloading support integrity comparison; they are not independent verification of upstream authenticity. The installed app does not update or download anything.

Before a Microsoft Store release: complete third-party license and model redistribution review, choose the project's license, provide all required corresponding sources for GPL/native components, create and sign an MSIX with the publisher's identity, review Store policies/capabilities and accessibility, scan the final package, test on clean Windows machines without internet, and run the Windows App Certification Kit. Do not describe this development build as certified or totally secure.
