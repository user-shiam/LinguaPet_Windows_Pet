"""Local inference over standard input/output. No network or automatic downloads."""
import json
import os
from pathlib import Path
import re
import socket
import sys
import wave

ROOT = Path(__file__).resolve().parent.parent / "OfflineRuntime"


def block_network(*args, **kwargs):
    raise PermissionError("Networking is disabled in the offline language worker")


# Defense in depth for Python dependencies; no server or network client is needed.
class OfflineSocket(socket.socket):
    def __init__(self, *args, **kwargs):
        block_network()

socket.socket = OfflineSocket
socket.create_connection = block_network
socket.getaddrinfo = block_network
os.environ["HF_HUB_OFFLINE"] = "1"
os.environ["TRANSFORMERS_OFFLINE"] = "1"
sys.stdout.reconfigure(encoding="utf-8")
sys.stdin.reconfigure(encoding="utf-8")


def validate(request):
    if request.get("language") not in ("en", "de"):
        raise ValueError("Choose English or German")
    text = request.get("text")
    if not isinstance(text, str) or not text.strip() or len(text) > 2000:
        raise ValueError("Enter between 1 and 2,000 characters")
    return text.strip()


def translate(text, source, target):
    if target not in ("en", "de"):
        raise ValueError("Choose English or German")
    if source == target:
        return text
    import ctranslate2
    import sentencepiece
    package = next((ROOT / "translations" / (source + "_" + target)).glob("*/sentencepiece.model"), None)
    if package is None:
        raise FileNotFoundError("Offline translation model is missing. Reinstall the complete language pack.")
    tokenizer = sentencepiece.SentencePieceProcessor(model_file=str(package))
    engine = ctranslate2.Translator(str(package.parent / "model"), device="cpu", compute_type="int8", intra_threads=2)
    paragraphs = []
    for paragraph in text.splitlines():
        if not paragraph.strip():
            paragraphs.append("")
            continue
        sentences = re.split(r"(?<=[.!?])\s+", paragraph.strip())
        output = []
        for sentence in sentences:
            tokens = tokenizer.encode(sentence, out_type=str)
            # Keep every token; long sentences are split instead of silently truncated.
            for start in range(0, len(tokens), 180):
                result = engine.translate_batch([tokens[start:start + 180]], beam_size=4,
                                                max_decoding_length=512, replace_unknowns=True)
                output.append(tokenizer.decode(result[0].hypotheses[0]))
        paragraphs.append(" ".join(output))
    return "\n".join(paragraphs)


def meaning(word, language):
    if not re.fullmatch(r"[^\W\d_]+(?:['’-][^\W\d_]+)*", word, re.UNICODE):
        return None
    if language == "de":
        files = list((ROOT / "dictionaries" / "german").rglob("openthesaurus.txt"))
        if not files:
            raise FileNotFoundError("Offline German dictionary is missing")
        groups = []
        for line in files[0].read_text(encoding="utf-8-sig").splitlines():
            if line.startswith("#"):
                continue
            terms = line.split(";")
            if any(re.sub(r"\s*\(.*?\)", "", term).strip().casefold() == word.casefold() for term in terms):
                groups.append(" · ".join(terms))
                if len(groups) == 3:
                    break
        if not groups:
            return None
        return {"definition": "Related words / synonyms:\n" + "\n".join(groups), "provider": "OpenThesaurus · CC BY-SA 4.0", "phonetic": None}
    folder = ROOT / "dictionaries" / "wordnet"
    definitions = []
    for part, label in (("noun", "noun"), ("verb", "verb"), ("adj", "adjective"), ("adv", "adverb")):
        data = folder / ("data." + part)
        if not data.exists():
            raise FileNotFoundError("Offline English dictionary is missing")
        for line in data.read_text(encoding="utf-8").splitlines():
            if not line or not line[0].isdigit():
                continue
            header, _, gloss = line.partition(" | ")
            fields = header.split()
            words = fields[4:4 + int(fields[3], 16) * 2:2]
            if word.casefold() in (item.replace("_", " ").casefold() for item in words):
                definitions.append("(" + label + ") " + gloss.strip())
                if len(definitions) == 3:
                    return {"definition": "\n".join(definitions), "provider": "Princeton WordNet 3.0", "phonetic": None}
    return {"definition": "\n".join(definitions), "provider": "Princeton WordNet 3.0", "phonetic": None} if definitions else None


def speak(text, language, output, slowly):
    from piper import PiperVoice, SynthesisConfig
    voice = PiperVoice.load(str(ROOT / "voices" / language / "voice.onnx"))
    with wave.open(output, "wb") as wav:
        voice.synthesize_wav(text, wav, syn_config=SynthesisConfig(length_scale=1.25 if slowly else 1.0))
    return {"audio": output}


def main():
    try:
        line = sys.stdin.readline(32769)
        if len(line) > 32768:
            raise ValueError("Request is too large")
        request = json.loads(line)
        text = validate(request)
        operation = request.get("operation")
        if operation == "translate":
            value = translate(text, request["language"], request.get("target"))
        elif operation == "meaning":
            value = meaning(text, request["language"])
        elif operation == "speak":
            # The output is supplied by the parent, never derived from selected text.
            value = speak(text, request["language"], request["output"], request.get("slowly", False))
        else:
            raise ValueError("Unknown local operation")
        print(json.dumps({"ok": True, "value": value}, ensure_ascii=False))
    except Exception as error:
        print(json.dumps({"ok": False, "error": str(error)}, ensure_ascii=False))
        sys.exit(1)


if __name__ == "__main__":
    main()
