# Third-party notices

The complete offline distribution retains upstream license files, model cards and dependency metadata inside OfflineRuntime. Do not strip these when packaging.

- Piper 1.8.0: OHF-Voice/piper1-gpl, GPL-3.0. Includes eSpeak NG phonemization and its license obligations. Matching Piper source archive is in OfflineRuntime/licenses. Review complete corresponding source requirements for the shipped wheel and its native components before public distribution.
- English voice: en_US-ljspeech-medium, trained from scratch using the public-domain LJSpeech dataset. Model card is retained.
- German voice: de_DE-thorsten-medium, Thorsten dataset CC0. The model card reports fine-tuning from Lessac; dataset licensing alone does not establish all weight redistribution rights. Verify those rights before a Store release.
- Translation: Argos en_de/de_en packages 1.3, CTranslate2 4.8.2 (MIT), SentencePiece 0.2.1 (Apache-2.0). Package metadata and licenses are retained. Verify training/model licenses before a public release.
- English dictionary: Princeton WordNet 3.0, copyright Princeton University; its complete license is retained in OfflineRuntime/dictionaries/wordnet/LICENSE. Definitions are unmodified selections.
- German synonyms: OpenThesaurus, https://www.openthesaurus.de/, CC BY-SA 4.0, https://creativecommons.org/licenses/by-sa/4.0/. Data is unmodified; the app displays selected entries with attribution.
- Portable CPython 3.13.12: Python Software Foundation license, retained alongside the runtime.
- ONNX Runtime, NumPy, PyYAML, pathvalidate, packaging, protobuf and flatbuffers: see their .dist-info/license files in the bundled Python site-packages.

This project has not been certified by the Microsoft Store. The runtime's licenses are independent of the project's license decision. License notices and downloaded source alone are not a certification of distribution compliance.
